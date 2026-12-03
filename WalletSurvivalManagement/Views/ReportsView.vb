Option Strict On

Imports System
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
        Console.WriteLine(ConsoleHelper.Fit("Category", 24) & "Total".PadLeft(20) & "Share".PadLeft(10))
        Console.WriteLine(New String("-"c, 54))
        For Each line As ExpenseCategoryTotal In report.Categories
            Console.WriteLine(ConsoleHelper.Fit(line.CategoryName, 24) &
                              ConsoleHelper.FormatMoney(line.TotalCentavos).PadLeft(20) &
                              ConsoleHelper.FormatPercent(line.PercentOfTotal).PadLeft(10))
        Next
        Console.WriteLine(New String("-"c, 54))
        Console.WriteLine(ConsoleHelper.Fit("TOTAL", 24) & ConsoleHelper.FormatMoney(report.GrandTotalCentavos).PadLeft(20))
    End Sub

    Public Shared Sub DisplayBudgetReport(report As BudgetReport, month As Integer, year As Integer)
        ConsoleHelper.PrintHeader("BUDGET STATUS - " & month.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                  year.ToString(CultureInfo.InvariantCulture))
        If report.Statuses.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets are set for that month.")
            Return
        End If
        ConsoleHelper.PrintBudgetStatuses(report.Statuses, report.CategoryNames)
        Console.WriteLine("Total limit:     " & ConsoleHelper.FormatMoney(report.TotalLimitCentavos))
        Console.WriteLine("Total spent:     " & ConsoleHelper.FormatMoney(report.TotalSpentCentavos))
        Console.WriteLine("Total remaining: " & ConsoleHelper.FormatMoney(report.TotalRemainingCentavos))
        If report.OverBudgetCount > 0 Then
            Console.WriteLine("Over budget:     " & report.OverBudgetCount.ToString() & " categor" &
                              If(report.OverBudgetCount = 1, "y", "ies"))
        End If
    End Sub
End Class
