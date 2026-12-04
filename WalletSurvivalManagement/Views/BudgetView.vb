Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>Console presentation for budgets and their current status.</summary>
Public NotInheritable Class BudgetView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("BUDGETS", "View budgets", "View budgets for a month", "View status for a budget",
                                "Set budget", "Update budget limit", "Delete budget", "Back")
    End Sub

    Public Shared Sub DisplayBudgets(budgets As IList(Of Budget), categoryNames As Dictionary(Of Integer, String))
        ConsoleHelper.PrintHeader("ALL BUDGETS")
        If budgets Is Nothing OrElse budgets.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets yet.")
            Return
        End If
        DisplayBudgetRows(budgets, categoryNames)
    End Sub

    Public Shared Sub DisplayBudgetsForMonth(budgets As IList(Of Budget), month As Integer, year As Integer,
                                             categoryNames As Dictionary(Of Integer, String))
        ConsoleHelper.PrintHeader("BUDGETS FOR " & month.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                  year.ToString(CultureInfo.InvariantCulture))
        DisplayBudgetRows(budgets, categoryNames)
    End Sub

    Public Shared Sub DisplayBudgetStatus(status As BudgetStatus, categoryNames As Dictionary(Of Integer, String))
        ConsoleHelper.PrintHeader("BUDGET STATUS")
        Dim budget As Budget = status.Budget
        ConsoleHelper.PrintWrapped("Category: " & ConsoleHelper.LookupName(categoryNames, budget.CategoryId, "Category"))
        ConsoleHelper.PrintWrapped("Period: " & budget.BudgetMonth.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                   budget.BudgetYear.ToString(CultureInfo.InvariantCulture))
        ConsoleHelper.PrintWrapped("Budget: " & ConsoleHelper.FormatMoney(budget.LimitCentavos))
        ConsoleHelper.PrintWrapped("Spent: " & ConsoleHelper.FormatMoney(status.SpentCentavos))
        ConsoleHelper.PrintWrapped("Remaining: " & ConsoleHelper.FormatMoney(status.RemainingCentavos))
        ConsoleHelper.PrintWrapped("Used: " & ConsoleHelper.FormatPercent(status.PercentUsed))
        If status.IsOverBudget Then
            ConsoleHelper.PrintWarning("This budget has been exceeded.")
        ElseIf status.IsNearLimit Then
            ConsoleHelper.PrintWarning("This budget is nearly exhausted.")
        Else
            ConsoleHelper.PrintInfo("This budget is under control.")
        End If
    End Sub

    Private Shared Sub DisplayBudgetRows(budgets As IList(Of Budget), categoryNames As Dictionary(Of Integer, String))
        If budgets Is Nothing OrElse budgets.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets are set for this period.")
            Return
        End If
        Dim rows As New List(Of String())()
        For index As Integer = 0 To budgets.Count - 1
            Dim budget As Budget = budgets(index)
            Dim monthText As String = budget.BudgetMonth.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                      budget.BudgetYear.ToString(CultureInfo.InvariantCulture)
            rows.Add(New String() {(index + 1).ToString(), budget.BudgetId.ToString(),
                                   ConsoleHelper.LookupName(categoryNames, budget.CategoryId, "Category"),
                                   monthText, ConsoleHelper.FormatMoney(budget.LimitCentavos)})
        Next
        ConsoleHelper.PrintTable(New String() {"No.", "ID", "Category", "Period", "Limit"}, rows,
                                 New Integer() {6, 6, 21, 10, 21}, New Integer() {1, 4})
    End Sub
End Class
