Option Strict On

Imports System
Imports System.Collections.Generic

Namespace DataStructures
    '''Keeps expense totals by category ID.
    Public Class ExpenseDictionary
        Private ReadOnly _totals As New Dictionary(Of Integer, Long)()

        Public Sub AddExpense(categoryId As Integer, amountCentavos As Long)
            If amountCentavos < 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(amountCentavos), "An expense amount cannot be negative.")
            End If

            If _totals.ContainsKey(categoryId) Then
                _totals(categoryId) += amountCentavos
            Else
                _totals.Add(categoryId, amountCentavos)
            End If
        End Sub

        Public Function GetTotalByCategory(categoryId As Integer) As Long
            If _totals.ContainsKey(categoryId) Then
                Return _totals(categoryId)
            End If

            Return 0L
        End Function

        '''Returns a copy of the totals.
        Public Function GetAllTotals() As Dictionary(Of Integer, Long)
            Return New Dictionary(Of Integer, Long)(_totals)
        End Function
    End Class
End Namespace
