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
        Console.WriteLine()
        Console.WriteLine(ConsoleHelper.Fit("No.", 6) & ConsoleHelper.Fit("ID", 6) & ConsoleHelper.Fit("Goal", 20) & "Saved".PadLeft(16) &
                          "Target".PadLeft(16) & "Remaining".PadLeft(16) & "Progress".PadLeft(10) & "  Status")
        Console.WriteLine(New String("-"c, 106))
        For index As Integer = 0 To goals.Count - 1
            Dim progress As SavingsProgress = goals(index)
            Console.WriteLine(ConsoleHelper.Fit((index + 1).ToString(), 6) &
                              ConsoleHelper.Fit(progress.Goal.GoalId.ToString(), 6) &
                              ConsoleHelper.Fit(progress.Goal.Name, 20) &
                              ConsoleHelper.FormatMoney(progress.Goal.SavedCentavos).PadLeft(16) &
                              ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos).PadLeft(16) &
                              ConsoleHelper.FormatMoney(progress.RemainingCentavos).PadLeft(16) &
                              ConsoleHelper.FormatPercent(progress.PercentSaved).PadLeft(10) &
                              "  " & If(progress.IsReached, "Reached", "In progress"))
        Next
        Console.WriteLine(New String("-"c, 106))
    End Sub

    Public Shared Sub DisplayContribution(amount As Long, progress As SavingsProgress)
        ConsoleHelper.PrintInfo("Contributed " & ConsoleHelper.FormatMoney(amount) & " to '" & progress.Goal.Name & "'.")
        ConsoleHelper.PrintInfo("Saved " & ConsoleHelper.FormatMoney(progress.Goal.SavedCentavos) & " of " &
                                ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos) & " (" &
                                ConsoleHelper.FormatPercent(progress.PercentSaved) & ").")
        If progress.IsReached Then ConsoleHelper.PrintInfo("Goal reached!")
    End Sub
End Class
