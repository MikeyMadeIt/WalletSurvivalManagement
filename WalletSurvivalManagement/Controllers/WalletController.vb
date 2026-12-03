Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>Wallet menu: view, create, update, delete, survival estimate.</summary>
Public NotInheritable Class WalletController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            ShowMenu()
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

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("WALLETS")
        Console.WriteLine("1. View all wallets and total balance")
        Console.WriteLine("2. Create wallet")
        Console.WriteLine("3. Update wallet name or balance")
        Console.WriteLine("4. Delete wallet")
        Console.WriteLine("5. Get survival estimate")
        Console.WriteLine("6. Back")
    End Sub

    Private Shared Sub ViewWallets()
        Dim wallets As List(Of Wallet) = WalletService.GetAllWallets()
        ConsoleHelper.PrintHeader("ALL WALLETS")

        If wallets.Count = 0 Then
            ConsoleHelper.PrintInfo("No wallets yet.")
            Return
        End If

        Console.WriteLine(ConsoleHelper.Fit("ID", 6) & ConsoleHelper.Fit("Name", 24) & "Balance".PadLeft(20))
        Console.WriteLine(New String("-"c, 50))
        For Each wallet As Wallet In wallets
            Console.WriteLine(ConsoleHelper.Fit(wallet.WalletId.ToString(), 6) &
                              ConsoleHelper.Fit(wallet.Name, 24) &
                              ConsoleHelper.FormatMoney(wallet.BalanceCentavos).PadLeft(20))
        Next
        Console.WriteLine(New String("-"c, 50))
        Console.WriteLine(ConsoleHelper.Fit("", 6) & ConsoleHelper.Fit("TOTAL", 24) &
                          ConsoleHelper.FormatMoney(WalletService.GetTotalBalanceCentavos()).PadLeft(20))
    End Sub

    Private Shared Sub CreateWallet()
        Dim name As String = ConsoleHelper.ReadText("Wallet name: ")
        Dim balance As Long = ConsoleHelper.ReadPesos("Starting balance in pesos (0 or more): ", True)

        Dim newId As Integer = WalletService.CreateWallet(name, balance)
        ConsoleHelper.PrintInfo("Wallet created (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub UpdateWallet()
        Dim walletId As Integer = ConsoleHelper.PickWalletId()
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

        Dim typedName As String = ConsoleHelper.ReadOptionalText("New name [Enter = keep """ & wallet.Name & """]: ")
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
            ConsoleHelper.PrintInfo("Wallet updated.")
        Else
            ConsoleHelper.PrintError("That wallet was not found.")
        End If
    End Sub

    Private Shared Sub DeleteWallet()
        Dim walletId As Integer = ConsoleHelper.PickWalletId()
        If walletId = 0 Then
            Return
        End If

        If Not ConsoleHelper.Confirm("Delete this wallet? This cannot be undone") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If WalletService.DeleteWallet(walletId) Then
            ConsoleHelper.PrintInfo("Wallet deleted.")
        Else
            ConsoleHelper.PrintError("That wallet was not found.")
        End If
    End Sub

    Private Shared Sub ShowSurvivalEstimate()
        Dim walletId As Integer = ConsoleHelper.PickWalletId()
        If walletId = 0 Then
            Return
        End If

        Dim endDate As DateTime = DateTime.Today
        Dim startDate As DateTime = endDate.AddDays(-29)
        If Not ConsoleHelper.Confirm("Base the estimate on the last 30 days of spending?") Then
            ConsoleHelper.ReadDateRange(startDate, endDate)
        End If

        Dim days As Decimal? = WalletService.GetSurvivalEstimateDays(walletId, startDate, endDate)

        Console.WriteLine()
        If Not days.HasValue Then
            ConsoleHelper.PrintInfo("Cannot estimate: this wallet has no spending in that period.")
        ElseIf days.Value <= 0D Then
            ConsoleHelper.PrintInfo("This wallet has no money left (estimate: 0 days).")
        Else
            ConsoleHelper.PrintInfo("At the average daily spending of that period, this wallet will last about " &
                                    days.Value.ToString("N1", CultureInfo.InvariantCulture) & " day(s).")
        End If
    End Sub

End Class