Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement.Algorithms

''' <summary>
''' Builds the report data shown by ReportController: expense totals per category and
''' budget status for a month. It reuses TransactionService, BudgetService and the
''' existing algorithms, so the numbers always match the other menus.
''' Nothing here prints; the controller formats the output.
''' </summary>
Public NotInheritable Class ReportService

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Expense totals per category
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Totals the expenses per category, biggest first. Give both dates to limit the report
    ''' to a date range (inclusive), or give neither to include every transaction.
    ''' Throws ArgumentException if only one date is given or the start is after the end.
    ''' </summary>
    Public Shared Function GetExpenseReport(Optional startDate As DateTime? = Nothing,
                                            Optional endDate As DateTime? = Nothing) As ExpenseReport
        If startDate.HasValue <> endDate.HasValue Then
            Throw New ArgumentException("Give both a start date and an end date, or neither.")
        End If

        Dim transactions As List(Of Transaction)
        If startDate.HasValue AndAlso endDate.HasValue Then
            If startDate.Value.Date > endDate.Value.Date Then
                Throw New ArgumentException("The start date cannot be after the end date.")
            End If
            transactions = TransactionService.GetTransactionsByDateRange(startDate.Value.Date, endDate.Value.Date)
        Else
            transactions = TransactionService.GetAllTransactions()
        End If

        Dim totals As Dictionary(Of Integer, Long) = ExpenseGroupingAlgorithm.GroupExpensesByCategory(transactions)
        Dim names As Dictionary(Of Integer, String) = GetExpenseCategoryNames()

        Dim report As New ExpenseReport()
        For Each pair As KeyValuePair(Of Integer, Long) In totals
            report.GrandTotalCentavos += pair.Value
        Next

        For Each pair As KeyValuePair(Of Integer, Long) In totals
            Dim line As New ExpenseCategoryTotal()
            line.CategoryId = pair.Key
            line.CategoryName = If(names.ContainsKey(pair.Key), names(pair.Key), "Category #" & pair.Key.ToString())
            line.TotalCentavos = pair.Value
            If report.GrandTotalCentavos > 0L Then
                line.PercentOfTotal = Math.Round(CDec(pair.Value) / CDec(report.GrandTotalCentavos) * 100D, 2)
            End If
            report.Categories.Add(line)
        Next

        ' Biggest spending first.
        report.Categories.Sort(Function(a, b) b.TotalCentavos.CompareTo(a.TotalCentavos))

        Return report
    End Function

    ''' <summary>Expense report for one calendar month (month 1 - 12).</summary>
    Public Shared Function GetMonthlyExpenseReport(month As Integer, year As Integer) As ExpenseReport
        ValidateMonthAndYear(month, year)
        Dim firstDay As New DateTime(year, month, 1)
        Dim lastDay As DateTime = firstDay.AddMonths(1).AddDays(-1)
        Return GetExpenseReport(firstDay, lastDay)
    End Function

    ' ------------------------------------------------------------------
    ' Budget status
    ' ------------------------------------------------------------------

    ''' <summary>Status of every budget in one month, plus the combined totals.</summary>
    Public Shared Function GetBudgetReport(month As Integer, year As Integer) As BudgetReport
        ValidateMonthAndYear(month, year)

        Dim report As New BudgetReport()
        report.ReportMonth = month
        report.ReportYear = year
        report.Statuses = BudgetService.GetStatusesForMonth(month, year)
        report.CategoryNames = GetExpenseCategoryNames()

        For Each status As BudgetStatus In report.Statuses
            report.TotalLimitCentavos += status.Budget.LimitCentavos
            report.TotalSpentCentavos += status.SpentCentavos
            report.TotalRemainingCentavos += status.RemainingCentavos
            If status.IsOverBudget Then
                report.OverBudgetCount += 1
            End If
        Next

        Return report
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    Private Shared Sub ValidateMonthAndYear(month As Integer, year As Integer)
        If month < 1 OrElse month > 12 Then
            Throw New ArgumentException("The month must be between 1 and 12.", NameOf(month))
        End If

        If year < 1 OrElse year > 9999 Then
            Throw New ArgumentException("The year is not valid.", NameOf(year))
        End If
    End Sub

    Private Shared Function GetExpenseCategoryNames() As Dictionary(Of Integer, String)
        Dim names As New Dictionary(Of Integer, String)()
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeExpense)
            names(category.CategoryId) = category.Name
        Next
        Return names
    End Function

End Class

''' <summary>One row of the expense report. Not stored in the database.</summary>
Public Class ExpenseCategoryTotal
    Public Property CategoryId As Integer
    Public Property CategoryName As String = String.Empty
    Public Property TotalCentavos As Long
    Public Property PercentOfTotal As Decimal
End Class

''' <summary>Expense totals per category (biggest first) and their grand total.</summary>
Public Class ExpenseReport
    Public Property Categories As New List(Of ExpenseCategoryTotal)()
    Public Property GrandTotalCentavos As Long
End Class

''' <summary>Budget status of one month plus combined totals.</summary>
Public Class BudgetReport
    Public Property ReportMonth As Integer
    Public Property ReportYear As Integer
    Public Property Statuses As New List(Of BudgetStatus)()
    Public Property CategoryNames As New Dictionary(Of Integer, String)()
    Public Property TotalLimitCentavos As Long
    Public Property TotalSpentCentavos As Long
    Public Property TotalRemainingCentavos As Long
    Public Property OverBudgetCount As Integer
End Class