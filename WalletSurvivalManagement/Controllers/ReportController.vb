Option Strict On

Imports System
Imports System.Globalization

''' <summary>
''' Reports menu: expense totals per category and budget status.
''' The numbers come from ReportService; this class only asks questions and prints.
''' </summary>
Public NotInheritable Class ReportController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            ShowMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 3)

            Try
                Select Case choice
                    Case 1 : ShowExpenseReport()
                    Case 2 : ShowBudgetReport()
                    Case 3 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("REPORTS")
        Console.WriteLine("1. Expense totals per category")
        Console.WriteLine("2. Budget status for a month")
        Console.WriteLine("3. Back")
    End Sub

    Private Shared Sub ShowExpenseReport()
        Console.WriteLine()
        Console.WriteLine("1. All time")
        Console.WriteLine("2. One month")
        Console.WriteLine("3. Custom date range")
        Dim choice As Integer = ConsoleHelper.ReadChoice("Period: ", 1, 3)

        Dim report As ExpenseReport
        Dim title As String

        Select Case choice
            Case 1
                report = ReportService.GetExpenseReport()
                title = "EXPENSES BY CATEGORY - ALL TIME"

            Case 2
                Dim month As Integer = ConsoleHelper.ReadMonth()
                Dim year As Integer = ConsoleHelper.ReadYear()
                report = ReportService.GetMonthlyExpenseReport(month, year)
                title = "EXPENSES BY CATEGORY - " & month.ToString("00", CultureInfo.InvariantCulture) & "/" &
                        year.ToString(CultureInfo.InvariantCulture)

            Case Else
                Dim startDate As DateTime
                Dim endDate As DateTime
                ConsoleHelper.ReadDateRange(startDate, endDate)
                report = ReportService.GetExpenseReport(startDate, endDate)
                title = "EXPENSES BY CATEGORY - " & startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) &
                        " TO " & endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Select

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
        Console.WriteLine(ConsoleHelper.Fit("TOTAL", 24) &
                          ConsoleHelper.FormatMoney(report.GrandTotalCentavos).PadLeft(20))
    End Sub

    Private Shared Sub ShowBudgetReport()
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim report As BudgetReport = ReportService.GetBudgetReport(month, year)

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