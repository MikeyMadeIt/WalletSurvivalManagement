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
        Dim rows As New List(Of String())()
        For Each wallet As Wallet In wallets
            rows.Add(New String() {wallet.WalletId.ToString(), wallet.Name, ConsoleHelper.FormatMoney(wallet.BalanceCentavos)})
        Next
        rows.Add(New String() {String.Empty, "TOTAL", ConsoleHelper.FormatMoney(totalCentavos)})
        ConsoleHelper.PrintTable(New String() {"ID", "Wallet", "Balance"}, rows, New Integer() {6, 29, 21}, New Integer() {0, 2})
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
