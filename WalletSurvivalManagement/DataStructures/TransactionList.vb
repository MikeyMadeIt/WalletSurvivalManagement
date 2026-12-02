Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace DataStructures
    '''Keeps transactions in a list.
    Public Class TransactionList
        Private ReadOnly _transactions As New List(Of Transaction)()

        Public Sub AddTransaction(transaction As Transaction)
            If transaction Is Nothing Then
                Throw New ArgumentNullException(NameOf(transaction))
            End If

            _transactions.Add(transaction)
        End Sub

        '''Returns a copy of the list.
        Public Function GetAllTransactions() As List(Of Transaction)
            Return New List(Of Transaction)(_transactions)
        End Function

        '''Removes a transaction by ID.
        Public Function RemoveTransaction(transactionId As Integer) As Boolean
            For index As Integer = 0 To _transactions.Count - 1
                If _transactions(index).TransactionId = transactionId Then
                    _transactions.RemoveAt(index)
                    Return True
                End If
            Next

            Return False
        End Function
    End Class
End Namespace
