Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>Budget menu: view, status, set, update limit, delete.</summary>
Public NotInheritable Class BudgetController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            ShowMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

            Try
                Select Case choice
                    Case 1 : ViewBudgets()
                    Case 2 : ViewBudgetStatus()
                    Case 3 : SetBudget()
                    Case 4 : UpdateBudgetLimit()
                    Case 5 : DeleteBudget()
                    Case 6 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("BUDGETS")
        Console.WriteLine("1. View budgets")
        Console.WriteLine("2. View budget status (spent, remaining, percentage)")
        Console.WriteLine("3. Set budget")
        Console.WriteLine("4. Update budget limit")
        Console.WriteLine("5. Delete budget")
        Console.WriteLine("6. Back")
    End Sub

    ' Returns False when there are no budgets (and says so).
    Private Shared Function PrintBudgetList() As Boolean
        Dim budgets As List(Of Budget) = BudgetService.GetAllBudgets()
        If budgets.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets yet.")
            Return False
        End If

        Dim names As Dictionary(Of Integer, String) = ConsoleHelper.GetCategoryNames()

        Console.WriteLine()
        Console.WriteLine(ConsoleHelper.Fit("ID", 6) & ConsoleHelper.Fit("Category", 20) &
                          ConsoleHelper.Fit("Month", 12) & "Limit".PadLeft(18))
        Console.WriteLine(New String("-"c, 56))
        For Each budget As Budget In budgets
            Dim monthText As String = budget.BudgetMonth.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                      budget.BudgetYear.ToString(CultureInfo.InvariantCulture)
            Console.WriteLine(ConsoleHelper.Fit(budget.BudgetId.ToString(), 6) &
                              ConsoleHelper.Fit(ConsoleHelper.LookupName(names, budget.CategoryId, "Category"), 20) &
                              ConsoleHelper.Fit(monthText, 12) &
                              ConsoleHelper.FormatMoney(budget.LimitCentavos).PadLeft(18))
        Next
        Console.WriteLine(New String("-"c, 56))
        Return True
    End Function

    Private Shared Sub ViewBudgets()
        ConsoleHelper.PrintHeader("ALL BUDGETS")
        PrintBudgetList()
    End Sub

    Private Shared Sub ViewBudgetStatus()
        ConsoleHelper.PrintHeader("BUDGET STATUS")
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim statuses As List(Of BudgetStatus) = BudgetService.GetStatusesForMonth(month, year)
        If statuses.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets are set for " & month.ToString("00", CultureInfo.InvariantCulture) &
                                    "/" & year.ToString(CultureInfo.InvariantCulture) & ".")
            Return
        End If

        ConsoleHelper.PrintBudgetStatuses(statuses, ConsoleHelper.GetCategoryNames())
    End Sub

    Private Shared Sub SetBudget()
        ConsoleHelper.PrintHeader("SET BUDGET")
        Dim categoryId As Integer = ConsoleHelper.PickCategoryId(Transaction.TypeExpense)
        If categoryId = 0 Then
            Return
        End If

        Dim limit As Long = ConsoleHelper.ReadPesos("Spending limit in pesos: ", False)
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim newId As Integer = BudgetService.SetBudget(categoryId, limit, month, year)
        ConsoleHelper.PrintInfo("Budget set (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateBudgetLimit()
        ConsoleHelper.PrintHeader("UPDATE BUDGET LIMIT")
        If Not PrintBudgetList() Then
            Return
        End If

        Dim budgetId As Integer = ConsoleHelper.ReadId("Budget ID: ")
        Dim limit As Long = ConsoleHelper.ReadPesos("New spending limit in pesos: ", False)

        If BudgetService.UpdateBudgetLimit(budgetId, limit) Then
            ConsoleHelper.PrintInfo("Budget limit updated.")
        Else
            ConsoleHelper.PrintError("No budget with ID " & budgetId.ToString() & " was found.")
        End If
    End Sub

    Private Shared Sub DeleteBudget()
        ConsoleHelper.PrintHeader("DELETE BUDGET")
        If Not PrintBudgetList() Then
            Return
        End If

        Dim budgetId As Integer = ConsoleHelper.ReadId("Budget ID: ")
        If Not ConsoleHelper.Confirm("Delete this budget?") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If BudgetService.DeleteBudget(budgetId) Then
            ConsoleHelper.PrintInfo("Budget deleted.")
        Else
            ConsoleHelper.PrintError("No budget with ID " & budgetId.ToString() & " was found.")
        End If
    End Sub

End Class