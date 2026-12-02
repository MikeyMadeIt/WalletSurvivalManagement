' Transaction.vb
' Maps to the Transactions table in Database/schema.sql (one property per column).
' One class covers both income and expenses; Type tells which one it is.
Public Class Transaction
    ' The only values the Type column accepts (CHECK constraint in schema.sql).
    Public Const TypeIncome As String = "Income"
    Public Const TypeExpense As String = "Expense"

    Public Property TransactionId As Integer
    Public Property WalletId As Integer
    Public Property CategoryId As Integer
    Public Property Type As String = String.Empty

    ' Always positive, in integer centavos (150.75 pesos = 15075).
    ' Type decides whether it adds to or subtracts from the wallet.
    Public Property AmountCentavos As Long

    Public Property Description As String = String.Empty

    ' Stored as text "yyyy-MM-dd". Convert with DatabaseConnection.ToDbDate / FromDbDate.
    Public Property TransactionDate As DateTime = DateTime.Today
End Class
