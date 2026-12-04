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
            SavingsView.DisplayMenu()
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

    Private Shared Sub ViewGoals()
        ConsoleHelper.PrintHeader("GOALS AND PROGRESS")
        SavingsView.DisplayGoals(SavingsService.GetProgressForGoals(SavingsService.GetAllGoals()))
    End Sub

    Private Shared Sub CreateGoal()
        ConsoleHelper.PrintHeader("CREATE GOAL")
        Dim name As String = ConsoleHelper.ReadText("Goal name: ")
        Dim target As Long = ConsoleHelper.ReadPesos("Target amount in pesos: ", False)

        Dim newId As Integer = SavingsService.CreateGoal(name, target)
        ConsoleHelper.PrintSuccess("Goal created (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateGoal()
        ConsoleHelper.PrintHeader("UPDATE GOAL")
        Dim goals As List(Of SavingsProgress) = SavingsService.GetProgressForGoals(SavingsService.GetAllGoals())
        SavingsView.DisplayGoals(goals)
        If goals.Count = 0 Then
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

        Dim typedName As String = ConsoleHelper.ReadOptionalText("New name [Enter = keep """ & progress.Goal.Name & """]: ", ConsoleHelper.MaxNameLength)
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
            ConsoleHelper.PrintSuccess("Goal updated.")
        Else
            ConsoleHelper.PrintError("No goal with ID " & goalId.ToString() & " was found.")
        End If
    End Sub

    Private Shared Sub Contribute()
        ConsoleHelper.PrintHeader("CONTRIBUTE TO A GOAL")
        Dim goals As List(Of SavingsProgress) = SavingsService.GetProgressForGoals(SavingsService.GetAllGoals())
        SavingsView.DisplayGoals(goals)
        If goals.Count = 0 Then
            Return
        End If

        Dim goalId As Integer = ConsoleHelper.ReadId("Goal ID: ")
        Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
        If walletId = 0 Then
            Return
        End If

        Dim amount As Long = ConsoleHelper.ReadPesos("Contribution in pesos: ", False)

        Dim result As SavingsProgress = SavingsService.Contribute(goalId, walletId, amount)
        SavingsView.DisplayContribution(amount, result)
    End Sub

    Private Shared Sub DeleteGoal()
        ConsoleHelper.PrintHeader("DELETE GOAL")
        Dim goals As List(Of SavingsProgress) = SavingsService.GetProgressForGoals(SavingsService.GetAllGoals())
        SavingsView.DisplayGoals(goals)
        If goals.Count = 0 Then
            Return
        End If

        Dim goalId As Integer = ConsoleHelper.ReadId("Goal ID: ")
        If Not ConsoleHelper.Confirm("Delete this goal? Money already moved out of wallets is NOT returned") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If SavingsService.DeleteGoal(goalId) Then
            ConsoleHelper.PrintSuccess("Goal deleted.")
        Else
            ConsoleHelper.PrintError("No goal with ID " & goalId.ToString() & " was found.")
        End If
    End Sub

End Class
