Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace Algorithms
    '''Searches transactions by ID.
    Public NotInheritable Class SearchingAlgorithm
        Private Sub New()
        End Sub

        '''Returns a matching transaction or Nothing.
        Public Shared Function LinearSearchByTransactionId(transactions As IEnumerable(Of Transaction),
                                                            transactionId As Integer) As Transaction
            If transactions Is Nothing Then
                Throw New ArgumentNullException(NameOf(transactions))
            End If

            For Each transaction As Transaction In transactions
                If transaction IsNot Nothing AndAlso transaction.TransactionId = transactionId Then
                    Return transaction
                End If
            Next

            Return Nothing
        End Function
    End Class
End Namespace
