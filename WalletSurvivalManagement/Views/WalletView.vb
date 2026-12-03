Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>Console presentation for wallet operations and survival estimates.</summary>
Public NotInheritable Class WalletView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("WALLETS", "View all wallets and total balance", "Create wallet",
                                "Update wallet name or balance", "Delete wallet", "Get survival estimate", "Back")
    End Sub

    Public Shared Sub DisplayWallets(wallets As IList(Of Wallet), totalCentavos As Long)
        ConsoleHelper.PrintHeader("ALL WALLETS")
        If wallets Is Nothing OrElse wallets.Count = 0 Then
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
                          ConsoleHelper.FormatMoney(totalCentavos).PadLeft(20))
    End Sub

    Public Shared Sub DisplaySurvivalEstimate(days As Decimal?)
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
