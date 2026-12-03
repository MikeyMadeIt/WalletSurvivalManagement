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
        Console.WriteLine("Category: " & ConsoleHelper.LookupName(categoryNames, budget.CategoryId, "Category"))
        Console.WriteLine("Period: " & budget.BudgetMonth.ToString("00", CultureInfo.InvariantCulture) & "/" &
                          budget.BudgetYear.ToString(CultureInfo.InvariantCulture))
        Console.WriteLine("Budget: " & ConsoleHelper.FormatMoney(budget.LimitCentavos))
        Console.WriteLine("Spent: " & ConsoleHelper.FormatMoney(status.SpentCentavos))
        Console.WriteLine("Remaining: " & ConsoleHelper.FormatMoney(status.RemainingCentavos))
        Console.WriteLine("Used: " & ConsoleHelper.FormatPercent(status.PercentUsed))
        If status.IsOverBudget Then
            ConsoleHelper.PrintError("This budget has been exceeded.")
        ElseIf status.IsNearLimit Then
            ConsoleHelper.PrintInfo("This budget is nearly exhausted.")
        Else
            ConsoleHelper.PrintInfo("This budget is under control.")
        End If
    End Sub

    Private Shared Sub DisplayBudgetRows(budgets As IList(Of Budget), categoryNames As Dictionary(Of Integer, String))
        If budgets Is Nothing OrElse budgets.Count = 0 Then
            ConsoleHelper.PrintInfo("No budgets are set for this period.")
            Return
        End If
        Console.WriteLine()
        Console.WriteLine(ConsoleHelper.Fit("No.", 6) & ConsoleHelper.Fit("ID", 6) & ConsoleHelper.Fit("Category", 20) &
                          ConsoleHelper.Fit("Month", 12) & "Limit".PadLeft(18))
        Console.WriteLine(New String("-"c, 62))
        For index As Integer = 0 To budgets.Count - 1
            Dim budget As Budget = budgets(index)
            Dim monthText As String = budget.BudgetMonth.ToString("00", CultureInfo.InvariantCulture) & "/" &
                                      budget.BudgetYear.ToString(CultureInfo.InvariantCulture)
            Console.WriteLine(ConsoleHelper.Fit((index + 1).ToString(), 6) &
                              ConsoleHelper.Fit(budget.BudgetId.ToString(), 6) &
                              ConsoleHelper.Fit(ConsoleHelper.LookupName(categoryNames, budget.CategoryId, "Category"), 20) &
                              ConsoleHelper.Fit(monthText, 12) & ConsoleHelper.FormatMoney(budget.LimitCentavos).PadLeft(18))
        Next
        Console.WriteLine(New String("-"c, 62))
    End Sub
End Class
