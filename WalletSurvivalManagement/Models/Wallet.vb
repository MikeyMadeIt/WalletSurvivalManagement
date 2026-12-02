' Wallet.vb
' Maps to the Wallets table in Database/schema.sql (one property per column).
Public Class Wallet
    Public Property WalletId As Integer
    Public Property Name As String = String.Empty

    ' Money is stored as integer centavos (150.75 pesos = 15075).
    Public Property BalanceCentavos As Long
End Class
