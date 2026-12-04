Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>Console presentation for reports.</summary>
Public NotInheritable Class ReportsView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("REPORTS", "Expense totals per category", "Budget status for a month", "Back")
    End Sub

    Public Shared Sub DisplayExpensePeriodMenu()
        ConsoleHelper.PrintMenu("REPORT PERIOD", "All time", "One month", "Custom date range")
    End Sub

    Public Shared Sub DisplayExpenseReport(report As ExpenseReport, title As String)
        ConsoleHelper.PrintHeader(title)
        If report.Categories.Count = 0 Then
            ConsoleHelper.PrintInfo("No expenses found for that period.")
            Return
        End If
        Dim rows As New List(Of String())()
        For Each line As ExpenseCategoryTotal In report.Categories
            rows.Add(New String() {line.CategoryName, ConsoleHelper.FormatMoney(line.TotalCentavos),
                                   ConsoleHelper.FormatPercent(line.PercentOfTotal)})
        Next
        rows.Add(New String() {"TOTAL", ConsoleHelper.FormatMoney(report.GrandTotalCentavos), String.Empty})
        ConsoleHelper.PrintTable(New String() {"Category", "Total", "Share"}, rows,
                                 New Integer() {28, 22, 10}, New Integer() {1, 2})
    End Sub

    Public Shared Sub DisplayBudgetReport(report As BudgetReport, month As Integer, year As Integer)
        ConsoleHelper.PrintHeader("BUDGET STATUS - " & month.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                  year.ToString(CultureInfo.InvariantCulture))
        If report.Statuses.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets are set for that month.")
            Return
        End If
        ConsoleHelper.PrintBudgetStatuses(report.Statuses, report.CategoryNames)
        ConsoleHelper.PrintWrapped("Total limit: " & ConsoleHelper.FormatMoney(report.TotalLimitCentavos))
        ConsoleHelper.PrintWrapped("Total spent: " & ConsoleHelper.FormatMoney(report.TotalSpentCentavos))
        ConsoleHelper.PrintWrapped("Total remaining: " & ConsoleHelper.FormatMoney(report.TotalRemainingCentavos))
        If report.OverBudgetCount > 0 Then
            ConsoleHelper.PrintWarning("Over budget: " & report.OverBudgetCount.ToString() & " categor" &
                              If(report.OverBudgetCount = 1, "y", "ies"))
        End If
    End Sub
End Class
