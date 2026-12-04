Option Strict On

Imports System

''' <summary>Wallet menu: view, create, update, delete, survival estimate.</summary>
Public NotInheritable Class WalletController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            WalletView.DisplayMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

            Try
                Select Case choice
                    Case 1 : ViewWallets()
                    Case 2 : CreateWallet()
                    Case 3 : UpdateWallet()
                    Case 4 : DeleteWallet()
                    Case 5 : ShowSurvivalEstimate()
                    Case 6 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub ViewWallets()
        Dim wallets As List(Of Wallet) = WalletService.GetAllWallets()
        WalletView.DisplayWallets(wallets, WalletService.GetTotalBalanceCentavos())
    End Sub

    Private Shared Sub CreateWallet()
        Dim name As String = ConsoleHelper.ReadText("Wallet name: ")
        Dim balance As Long = ConsoleHelper.ReadPesos("Starting balance in pesos (0 or more): ", True)

        Dim newId As Integer = WalletService.CreateWallet(name, balance)
        ConsoleHelper.PrintSuccess("Wallet created (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateWallet()
        Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
        If walletId = 0 Then
            Return
        End If

        Dim wallet As Wallet = WalletService.GetWalletById(walletId)
        If wallet Is Nothing Then
            ConsoleHelper.PrintError("That wallet was not found.")
            Return
        End If

        Dim newName As String = wallet.Name
        Dim newBalance As Long = wallet.BalanceCentavos

        Dim typedName As String = ConsoleHelper.ReadOptionalText("New name [Enter = keep """ & wallet.Name & """]: ", ConsoleHelper.MaxNameLength)
        If typedName.Length > 0 Then
            newName = typedName
        End If

        ConsoleHelper.TryReadOptionalPesos("New balance in pesos [Enter = keep " &
                                           ConsoleHelper.FormatMoney(wallet.BalanceCentavos) & "]: ",
                                           True, newBalance)

        If newName = wallet.Name AndAlso newBalance = wallet.BalanceCentavos Then
            ConsoleHelper.PrintInfo("Nothing was changed.")
            Return
        End If

        If WalletService.UpdateWallet(walletId, newName, newBalance) Then
            ConsoleHelper.PrintSuccess("Wallet updated.")
        Else
            ConsoleHelper.PrintError("That wallet was not found.")
        End If
    End Sub

    Private Shared Sub DeleteWallet()
        Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
        If walletId = 0 Then
            Return
        End If

        If Not ConsoleHelper.Confirm("Delete this wallet? This cannot be undone") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If WalletService.DeleteWallet(walletId) Then
            ConsoleHelper.PrintSuccess("Wallet deleted.")
        Else
            ConsoleHelper.PrintError("That wallet was not found.")
        End If
    End Sub

    Private Shared Sub ShowSurvivalEstimate()
        Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
        If walletId = 0 Then
            Return
        End If

        Dim endDate As DateTime = DateTime.Today
        Dim startDate As DateTime = endDate.AddDays(-29)
        If Not ConsoleHelper.Confirm("Base the estimate on the last 30 days of spending?") Then
            ConsoleHelper.ReadDateRange(startDate, endDate)
        End If

        Dim days As Decimal? = WalletService.GetSurvivalEstimateDays(walletId, startDate, endDate)

        WalletView.DisplaySurvivalEstimate(days)
    End Sub

End Class
