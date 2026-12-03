Option Strict On

Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace DataStructures
    '''Keeps transactions in a list.
    Public Class TransactionList
        Implements IEnumerable(Of Transaction)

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

        Public Function GetEnumerator() As IEnumerator(Of Transaction) Implements IEnumerable(Of Transaction).GetEnumerator
            Return _transactions.GetEnumerator()
        End Function

        Private Function GetNonGenericEnumerator() As IEnumerator Implements IEnumerable.GetEnumerator
            Return GetEnumerator()
        End Function
    End Class
End Namespace
