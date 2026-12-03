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
            ShowMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

            Try
                Select Case choice
                    Case 1 : WalletController.Run()
                    Case 2 : TransactionController.Run()
                    Case 3 : BudgetController.Run()
                    Case 4 : SavingsController.Run()
                    Case 5 : ReportController.Run()
                    Case 6
                        If ConsoleHelper.Confirm("Exit the program?") Then
                            Console.WriteLine("Goodbye!")
                            Return
                        End If
                End Select
            Catch ex As Exception
                ' A failure inside a menu must never close the whole program.
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("WALLET SURVIVAL MANAGEMENT - MAIN MENU")
        Console.WriteLine("1. Wallets")
        Console.WriteLine("2. Transactions")
        Console.WriteLine("3. Budgets")
        Console.WriteLine("4. Savings Goals")
        Console.WriteLine("5. Reports")
        Console.WriteLine("6. Exit")
    End Sub

End Class