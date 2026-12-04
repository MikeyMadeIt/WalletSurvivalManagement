Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Console presentation for savings goals and contribution results.</summary>
Public NotInheritable Class SavingsView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("SAVINGS GOALS", "View goals and progress", "Create goal",
                                "Update goal name or target", "Contribute from a wallet", "Delete goal", "Back")
    End Sub

    Public Shared Sub DisplayGoals(goals As IList(Of SavingsProgress))
        If goals Is Nothing OrElse goals.Count = 0 Then
            ConsoleHelper.PrintInfo("No savings goals yet.")
            Return
        End If
        Dim rows As New List(Of String())()
        For index As Integer = 0 To goals.Count - 1
            Dim progress As SavingsProgress = goals(index)
            rows.Add(New String() {(index + 1).ToString(), progress.Goal.GoalId.ToString(),
                                   progress.Goal.Name, If(progress.IsReached, "Reached", "In progress")})
        Next
        ConsoleHelper.PrintTable(New String() {"No.", "ID", "Savings goal", "Status"}, rows,
                                 New Integer() {6, 6, 38, 18}, New Integer() {1})
        Console.WriteLine()
        For index As Integer = 0 To goals.Count - 1
            If index > 0 Then Console.WriteLine()
            Dim progress As SavingsProgress = goals(index)
            ConsoleHelper.PrintWrapped("Saved: " & ConsoleHelper.FormatMoney(progress.Goal.SavedCentavos) &
                                       "  |  Target: " & ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos), "  ")
            ConsoleHelper.PrintWrapped("Remaining: " & ConsoleHelper.FormatMoney(progress.RemainingCentavos) &
                                       "  |  Progress: " & ConsoleHelper.FormatPercent(progress.PercentSaved), "  ")
        Next
    End Sub

    Public Shared Sub DisplayContribution(amount As Long, progress As SavingsProgress)
        ConsoleHelper.PrintSuccess("Contributed " & ConsoleHelper.FormatMoney(amount) & " to '" & progress.Goal.Name & "'.")
        ConsoleHelper.PrintInfo("Saved " & ConsoleHelper.FormatMoney(progress.Goal.SavedCentavos) & " of " &
                                ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos) & " (" &
                                ConsoleHelper.FormatPercent(progress.PercentSaved) & ").")
        If progress.IsReached Then ConsoleHelper.PrintSuccess("Goal reached!")
    End Sub
End Class
