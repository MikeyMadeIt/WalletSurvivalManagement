Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement.Algorithms

''' <summary>
''' Business logic for budgets: one spending limit per expense category per month.
''' Talks to BudgetRepository / CategoryRepository / TransactionRepository and uses
''' BudgetCalculationAlgorithm for the math. The Menus layer should call this class,
''' not the repositories directly.
''' </summary>
Public NotInheritable Class BudgetService

    ' A budget is "near its limit" when this percentage of it has been used.
    Public Const NearLimitPercent As Decimal = 80D

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Reading
    ' ------------------------------------------------------------------

    ''' <summary>Returns every budget, latest month first.</summary>
    Public Shared Function GetAllBudgets() As List(Of Budget)
        Return BudgetRepository.GetAll()
    End Function

    ''' <summary>Returns the budgets of one month (month 1 - 12).</summary>
    Public Shared Function GetBudgetsForMonth(month As Integer, year As Integer) As List(Of Budget)
        ValidatePeriod(month, year)
        Return BudgetRepository.GetByMonth(month, year)
    End Function

    ''' <summary>
    ''' Returns a budget together with how much was spent, what is left and its status.
    ''' Returns Nothing if the budget does not exist.
    ''' </summary>
    Public Shared Function GetBudgetStatus(budgetId As Integer) As BudgetStatus
        Dim budget As Budget = BudgetRepository.GetById(budgetId)
        If budget Is Nothing Then
            Return Nothing
        End If

        Return BuildStatus(budget, LoadMonthTransactions(budget.BudgetMonth, budget.BudgetYear))
    End Function

    ''' <summary>Returns the status of every budget of one month (transactions are loaded once).</summary>
    Public Shared Function GetStatusesForMonth(month As Integer, year As Integer) As List(Of BudgetStatus)
        ValidatePeriod(month, year)
        Dim budgets As List(Of Budget) = BudgetRepository.GetByMonth(month, year)
        Dim transactions As List(Of Transaction) = LoadMonthTransactions(month, year)
        Dim result As New List(Of BudgetStatus)()

        For Each budget As Budget In budgets
            result.Add(BuildStatus(budget, transactions))
        Next

        Return result
    End Function

    ' ------------------------------------------------------------------
    ' Writing
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Creates a budget for an Expense category and returns its new id.
    ''' Throws ArgumentException for bad input and InvalidOperationException if the
    ''' category does not exist, is not an expense category, or already has a budget that month.
    ''' </summary>
    Public Shared Function SetBudget(categoryId As Integer, limitCentavos As Long,
                                     month As Integer, year As Integer) As Integer
        If limitCentavos <= 0 Then
            Throw New ArgumentException("The budget limit must be greater than zero.", NameOf(limitCentavos))
        End If

        If month < 1 OrElse month > 12 Then
            Throw New ArgumentException("The month must be between 1 and 12.", NameOf(month))
        End If

        If year < 1 OrElse year > 9999 Then
            Throw New ArgumentException("The year must be between 1 and 9999.", NameOf(year))
        End If

        Dim category As Category = CategoryRepository.GetById(categoryId)
        If category Is Nothing Then
            Throw New InvalidOperationException("The category does not exist.")
        End If

        If category.Type <> Transaction.TypeExpense Then
            Throw New InvalidOperationException("A budget can only be set for an expense category.")
        End If

        If BudgetRepository.GetByCategoryAndMonth(categoryId, month, year) IsNot Nothing Then
            Throw New InvalidOperationException("This category already has a budget for that month.")
        End If

        Dim budget As New Budget With {
            .CategoryId = categoryId,
            .LimitCentavos = limitCentavos,
            .BudgetMonth = month,
            .BudgetYear = year
        }

        Return BudgetRepository.Add(budget)
    End Function

    ''' <summary>Changes only the limit of a budget. Returns False if the budget does not exist.</summary>
    Public Shared Function UpdateBudgetLimit(budgetId As Integer, newLimitCentavos As Long) As Boolean
        If newLimitCentavos <= 0 Then
            Throw New ArgumentException("The budget limit must be greater than zero.", NameOf(newLimitCentavos))
        End If

        Dim budget As Budget = BudgetRepository.GetById(budgetId)
        If budget Is Nothing Then
            Return False
        End If

        budget.LimitCentavos = newLimitCentavos
        Return BudgetRepository.Update(budget)
    End Function

    ''' <summary>Deletes a budget. Returns False if it does not exist.</summary>
    Public Shared Function DeleteBudget(budgetId As Integer) As Boolean
        Return BudgetRepository.Delete(budgetId)
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    Private Shared Function LoadMonthTransactions(month As Integer, year As Integer) As List(Of Transaction)
        Dim firstDay As New DateTime(year, month, 1)
        Dim lastDay As DateTime = firstDay.AddMonths(1).AddDays(-1)
        Return TransactionRepository.GetByDateRange(firstDay, lastDay)
    End Function

    Private Shared Sub ValidatePeriod(month As Integer, year As Integer)
        If month < 1 OrElse month > 12 Then
            Throw New ArgumentException("The month must be between 1 and 12.", NameOf(month))
        End If
        If year < 1 OrElse year > 9999 Then
            Throw New ArgumentException("The year must be between 1 and 9999.", NameOf(year))
        End If
    End Sub

    Private Shared Function BuildStatus(budget As Budget,
                                        transactions As IEnumerable(Of Transaction)) As BudgetStatus
        Dim spent As Long = BudgetCalculationAlgorithm.CalculateSpentCentavos(budget, transactions)
        Dim remaining As Long = BudgetCalculationAlgorithm.CalculateRemainingCentavos(budget, transactions)
        Dim percent As Decimal = BudgetCalculationAlgorithm.CalculatePercentageUsed(budget, transactions)

        Return New BudgetStatus With {
            .Budget = budget,
            .SpentCentavos = spent,
            .RemainingCentavos = remaining,
            .PercentUsed = Math.Round(percent, 2),
            .IsOverBudget = remaining < 0,
            .IsNearLimit = remaining >= 0 AndAlso percent >= NearLimitPercent
        }
    End Function

End Class

''' <summary>A budget plus its calculated numbers. Not stored in the database.</summary>
Public Class BudgetStatus
    Public Property Budget As Budget
    Public Property SpentCentavos As Long
    Public Property RemainingCentavos As Long      ' can be negative
    Public Property PercentUsed As Decimal
    Public Property IsOverBudget As Boolean
    Public Property IsNearLimit As Boolean         ' at/above 80% but not over
End Class
