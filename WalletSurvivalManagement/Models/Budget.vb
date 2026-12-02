' Budget.vb
' Maps to the Budgets table in Database/schema.sql (one property per column).
' One spending limit per category per month.
Public Class Budget
    Public Property BudgetId As Integer
    Public Property CategoryId As Integer

    ' Spending limit in integer centavos (150.75 pesos = 15075).
    Public Property LimitCentavos As Long

    Public Property BudgetMonth As Integer   ' 1 - 12
    Public Property BudgetYear As Integer
End Class