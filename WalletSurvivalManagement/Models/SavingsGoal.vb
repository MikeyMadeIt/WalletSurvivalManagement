' SavingsGoal.vb
' Maps to the SavingsGoals table in Database/schema.sql (one property per column).
Public Class SavingsGoal
    Public Property GoalId As Integer
    Public Property Name As String = String.Empty

    ' Both amounts are integer centavos (150.75 pesos = 15075).
    Public Property TargetCentavos As Long

    ' Running total of contributions so far.
    Public Property SavedCentavos As Long
End Class