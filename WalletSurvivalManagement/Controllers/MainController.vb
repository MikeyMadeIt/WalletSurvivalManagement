Option Strict On

Imports System

''' <summary>
''' Owns the main loop and routes to the correct subcontroller.
''' Each subcontroller runs its own menu and returns here when the user picks Back.
''' </summary>
Public NotInheritable Class MainController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            MainMenuView.DisplayMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 7)

            Try
                Select Case choice
                    Case 1 : WalletController.Run()
                    Case 2 : TransactionController.Run()
                    Case 3 : BudgetController.Run()
                    Case 4 : SavingsController.Run()
                    Case 5 : ReportController.Run()
                    Case 6 : CategoryController.Run()
                    Case 7
                        If ConsoleHelper.Confirm("Exit the program?") Then
                            MainMenuView.DisplayGoodbye()
                            Return
                        End If
                End Select
            Catch ex As Exception
                ' A failure inside a menu must never close the whole program.
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

End Class
