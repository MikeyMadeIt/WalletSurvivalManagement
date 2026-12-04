Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Budget menu: view, status, set, update limit, delete.</summary>
Public NotInheritable Class BudgetController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            BudgetView.DisplayMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 7)

            Try
                Select Case choice
                    Case 1 : ViewBudgets()
                    Case 2 : ViewBudgetsForMonth()
                    Case 3 : ViewBudgetStatus()
                    Case 4 : SetBudget()
                    Case 5 : UpdateBudgetLimit()
                    Case 6 : DeleteBudget()
                    Case 7 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ViewBudgets()
        BudgetView.DisplayBudgets(BudgetService.GetAllBudgets(), TransactionService.GetCategoryNames())
    End Sub

    Private Shared Sub ViewBudgetsForMonth()
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()
        Dim budgets As List(Of Budget) = BudgetService.GetBudgetsForMonth(month, year)
        BudgetView.DisplayBudgetsForMonth(budgets, month, year, TransactionService.GetCategoryNames())
    End Sub

    Private Shared Sub ViewBudgetStatus()
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim budgets As List(Of Budget) = BudgetService.GetBudgetsForMonth(month, year)
        If budgets.Count = 0 Then
            BudgetView.DisplayBudgetsForMonth(budgets, month, year, TransactionService.GetCategoryNames())
            Return
        End If

        BudgetView.DisplayBudgetsForMonth(budgets, month, year, TransactionService.GetCategoryNames())
        Dim budgetId As Integer = ConsoleHelper.ReadId("Budget ID to inspect: ")
        If Not budgets.Exists(Function(item) item.BudgetId = budgetId) Then
            ConsoleHelper.PrintError("That budget is not part of the selected month.")
            Return
        End If

        Dim status As BudgetStatus = BudgetService.GetBudgetStatus(budgetId)
        If status Is Nothing Then
            ConsoleHelper.PrintError("The selected budget no longer exists.")
            Return
        End If
        BudgetView.DisplayBudgetStatus(status, TransactionService.GetCategoryNames())
    End Sub

    Private Shared Sub SetBudget()
        ConsoleHelper.PrintHeader("SET BUDGET")
        Dim categoryId As Integer = ConsoleHelper.PickCategoryId(Transaction.TypeExpense,
            TransactionService.GetCategoriesByType(Transaction.TypeExpense))
        If categoryId = 0 Then
            Return
        End If

        Dim limit As Long = ConsoleHelper.ReadPesos("Spending limit in pesos: ", False)
        Dim month As Integer = ConsoleHelper.ReadMonth()
        Dim year As Integer = ConsoleHelper.ReadYear()

        Dim newId As Integer = BudgetService.SetBudget(categoryId, limit, month, year)
        ConsoleHelper.PrintSuccess("Budget set (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateBudgetLimit()
        ConsoleHelper.PrintHeader("UPDATE BUDGET LIMIT")
        Dim budgets As List(Of Budget) = BudgetService.GetAllBudgets()
        BudgetView.DisplayBudgets(budgets, TransactionService.GetCategoryNames())
        If budgets.Count = 0 Then
            Return
        End If

        Dim budgetId As Integer = ConsoleHelper.ReadId("Budget ID: ")
        Dim limit As Long = ConsoleHelper.ReadPesos("New spending limit in pesos: ", False)

        If BudgetService.UpdateBudgetLimit(budgetId, limit) Then
            ConsoleHelper.PrintSuccess("Budget limit updated.")
        Else
            ConsoleHelper.PrintError("No budget with ID " & budgetId.ToString() & " was found.")
        End If
    End Sub

    Private Shared Sub DeleteBudget()
        ConsoleHelper.PrintHeader("DELETE BUDGET")
        Dim budgets As List(Of Budget) = BudgetService.GetAllBudgets()
        BudgetView.DisplayBudgets(budgets, TransactionService.GetCategoryNames())
        If budgets.Count = 0 Then
            Return
        End If

        Dim budgetId As Integer = ConsoleHelper.ReadId("Budget ID: ")
        If Not ConsoleHelper.Confirm("Delete this budget?") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If BudgetService.DeleteBudget(budgetId) Then
            ConsoleHelper.PrintSuccess("Budget deleted.")
        Else
            ConsoleHelper.PrintError("No budget with ID " & budgetId.ToString() & " was found.")
        End If
    End Sub

End Class
