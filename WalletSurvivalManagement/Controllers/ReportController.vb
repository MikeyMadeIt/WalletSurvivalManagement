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
            ReportsView.DisplayMenu()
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

    Private Shared Sub ShowExpenseReport()
        ReportsView.DisplayExpensePeriodMenu()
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

        ReportsView.DisplayExpenseReport(report, title)
    End Sub

    Private Shared Sub ShowBudgetReport()
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim report As BudgetReport = ReportService.GetBudgetReport(month, year)

        ReportsView.DisplayBudgetReport(report, month, year)
    End Sub

End Class
