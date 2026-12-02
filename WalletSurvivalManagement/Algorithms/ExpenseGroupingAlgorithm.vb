Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement
Imports WalletSurvivalManagement.DataStructures

Namespace Algorithms
    ''' <summary>Totals expenses by category ID.</summary>
    Public NotInheritable Class ExpenseGroupingAlgorithm
        Private Sub New()
        End Sub

        Public Shared Function GroupExpensesByCategory(
            transactions As IEnumerable(Of Transaction)) As Dictionary(Of Integer, Long)
            If transactions Is Nothing Then
                Throw New ArgumentNullException(NameOf(transactions))
            End If

            Dim totals As New ExpenseDictionary()
            For Each transaction As Transaction In transactions
                If transaction IsNot Nothing AndAlso transaction.Type = Transaction.TypeExpense Then
                    totals.AddExpense(transaction.CategoryId, transaction.AmountCentavos)
                End If
            Next

            Return totals.GetAllTotals()
        End Function
    End Class
End Namespace
