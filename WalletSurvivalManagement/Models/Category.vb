' Category.vb
' Maps to the Categories table in Database/schema.sql (one property per column).
Public Class Category
    Public Property CategoryId As Integer
    Public Property Name As String = String.Empty

    ' "Income" or "Expense" (use Transaction.TypeIncome / Transaction.TypeExpense).
    Public Property Type As String = String.Empty
End Class
