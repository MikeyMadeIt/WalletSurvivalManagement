Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Savings goals menu: progress, create, update, contribute, delete.</summary>
Public NotInheritable Class SavingsController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            ShowMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

            Try
                Select Case choice
                    Case 1 : ViewGoals()
                    Case 2 : CreateGoal()
                    Case 3 : UpdateGoal()
                    Case 4 : Contribute()
                    Case 5 : DeleteGoal()
                    Case 6 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("SAVINGS GOALS")
        Console.WriteLine("1. View goals and progress")
        Console.WriteLine("2. Create goal")
        Console.WriteLine("3. Update goal name or target")
        Console.WriteLine("4. Contribute from a wallet")
        Console.WriteLine("5. Delete goal")
        Console.WriteLine("6. Back")
    End Sub

    ' Returns False when there are no goals (and says so).
    Private Shared Function PrintGoalList() As Boolean
        Dim goals As List(Of SavingsProgress) = SavingsService.GetAllProgress()
        If goals.Count = 0 Then
            ConsoleHelper.PrintInfo("No savings goals yet.")
            Return False
        End If

        Console.WriteLine()
        Console.WriteLine(ConsoleHelper.Fit("ID", 6) & ConsoleHelper.Fit("Goal", 20) & "Saved".PadLeft(16) &
                          "Target".PadLeft(16) & "Remaining".PadLeft(16) & "Progress".PadLeft(10) & "  Status")
        Console.WriteLine(New String("-"c, 100))
        For Each progress As SavingsProgress In goals
            Dim status As String = If(progress.IsReached, "Reached", "In progress")
            Console.WriteLine(ConsoleHelper.Fit(progress.Goal.GoalId.ToString(), 6) &
                              ConsoleHelper.Fit(progress.Goal.Name, 20) &
                              ConsoleHelper.FormatMoney(progress.Goal.SavedCentavos).PadLeft(16) &
                              ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos).PadLeft(16) &
                              ConsoleHelper.FormatMoney(progress.RemainingCentavos).PadLeft(16) &
                              ConsoleHelper.FormatPercent(progress.PercentSaved).PadLeft(10) &
                              "  " & status)
        Next
        Console.WriteLine(New String("-"c, 100))
        Return True
    End Function

    Private Shared Sub ViewGoals()
        ConsoleHelper.PrintHeader("GOALS AND PROGRESS")
        PrintGoalList()
    End Sub

    Private Shared Sub CreateGoal()
        ConsoleHelper.PrintHeader("CREATE GOAL")
        Dim name As String = ConsoleHelper.ReadText("Goal name: ")
        Dim target As Long = ConsoleHelper.ReadPesos("Target amount in pesos: ", False)

        Dim newId As Integer = SavingsService.CreateGoal(name, target)
        ConsoleHelper.PrintInfo("Goal created (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateGoal()
        ConsoleHelper.PrintHeader("UPDATE GOAL")
        If Not PrintGoalList() Then
            Return
        End If

        Dim goalId As Integer = ConsoleHelper.ReadId("Goal ID: ")
        Dim progress As SavingsProgress = SavingsService.GetProgress(goalId)
        If progress Is Nothing Then
            ConsoleHelper.PrintError("No goal with ID " & goalId.ToString() & " was found.")
            Return
        End If

        Dim newName As String = progress.Goal.Name
        Dim newTarget As Long = progress.Goal.TargetCentavos

        Dim typedName As String = ConsoleHelper.ReadOptionalText("New name [Enter = keep """ & progress.Goal.Name & """]: ")
        If typedName.Length > 0 Then
            newName = typedName
        End If

        ConsoleHelper.TryReadOptionalPesos("New target in pesos [Enter = keep " &
                                           ConsoleHelper.FormatMoney(progress.Goal.TargetCentavos) & "]: ",
                                           False, newTarget)

        If newName = progress.Goal.Name AndAlso newTarget = progress.Goal.TargetCentavos Then
            ConsoleHelper.PrintInfo("Nothing was changed.")
            Return
        End If

        If SavingsService.UpdateGoal(goalId, newName, newTarget) Then
            ConsoleHelper.PrintInfo("Goal updated.")
        Else
            ConsoleHelper.PrintError("No goal with ID " & goalId.ToString() & " was found.")
        End If
    End Sub

    Private Shared Sub Contribute()
        ConsoleHelper.PrintHeader("CONTRIBUTE TO A GOAL")
        If Not PrintGoalList() Then
            Return
        End If

        Dim goalId As Integer = ConsoleHelper.ReadId("Goal ID: ")
        Dim walletId As Integer = ConsoleHelper.PickWalletId()
        If walletId = 0 Then
            Return
        End If

        Dim amount As Long = ConsoleHelper.ReadPesos("Contribution in pesos: ", False)

        Dim result As SavingsProgress = SavingsService.Contribute(goalId, walletId, amount)
        ConsoleHelper.PrintInfo("Contributed " & ConsoleHelper.FormatMoney(amount) & " to '" & result.Goal.Name & "'.")
        ConsoleHelper.PrintInfo("Saved " & ConsoleHelper.FormatMoney(result.Goal.SavedCentavos) & " of " &
                                ConsoleHelper.FormatMoney(result.Goal.TargetCentavos) & " (" &
                                ConsoleHelper.FormatPercent(result.PercentSaved) & ").")
        If result.IsReached Then
            ConsoleHelper.PrintInfo("Goal reached!")
        End If
    End Sub

    Private Shared Sub DeleteGoal()
        ConsoleHelper.PrintHeader("DELETE GOAL")
        If Not PrintGoalList() Then
            Return
        End If

        Dim goalId As Integer = ConsoleHelper.ReadId("Goal ID: ")
        If Not ConsoleHelper.Confirm("Delete this goal? Money already moved out of wallets is NOT returned") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If SavingsService.DeleteGoal(goalId) Then
            ConsoleHelper.PrintInfo("Goal deleted.")
        Else
            ConsoleHelper.PrintError("No goal with ID " & goalId.ToString() & " was found.")
        End If
    End Sub

End Class