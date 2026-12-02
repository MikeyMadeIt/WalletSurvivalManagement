Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace DataStructures
    Public Enum TransactionUndoOperation
        Added
        Updated
        Deleted
    End Enum

    ''' <summary>Stores the snapshots needed to reverse one transaction change.</summary>
    Public Class TransactionUndoEntry
        Private ReadOnly _beforeTransaction As Transaction
        Private ReadOnly _afterTransaction As Transaction

        Public ReadOnly Property Operation As TransactionUndoOperation

        Public ReadOnly Property BeforeTransaction As Transaction
            Get
                Return CopyTransaction(_beforeTransaction)
            End Get
        End Property

        Public ReadOnly Property AfterTransaction As Transaction
            Get
                Return CopyTransaction(_afterTransaction)
            End Get
        End Property

        Friend Sub New(operation As TransactionUndoOperation,
                        beforeTransaction As Transaction,
                        afterTransaction As Transaction)
            Me.Operation = operation
            _beforeTransaction = CopyTransaction(beforeTransaction)
            _afterTransaction = CopyTransaction(afterTransaction)
        End Sub

        Private Shared Function CopyTransaction(source As Transaction) As Transaction
            If source Is Nothing Then
                Return Nothing
            End If

            Return New Transaction With {
                .TransactionId = source.TransactionId,
                .WalletId = source.WalletId,
                .CategoryId = source.CategoryId,
                .Type = source.Type,
                .AmountCentavos = source.AmountCentavos,
                .Description = source.Description,
                .TransactionDate = source.TransactionDate
            }
        End Function
    End Class

    ''' <summary>Keeps transaction changes in last-in, first-out order.</summary>
    Public Class TransactionStack
        Private ReadOnly _undoEntries As New Stack(Of TransactionUndoEntry)()

        Public ReadOnly Property Count As Integer
            Get
                Return _undoEntries.Count
            End Get
        End Property

        Public ReadOnly Property CanUndo As Boolean
            Get
                Return _undoEntries.Count > 0
            End Get
        End Property

        Public Sub RecordAdded(transaction As Transaction)
            ValidateSavedTransaction(transaction, NameOf(transaction))
            _undoEntries.Push(New TransactionUndoEntry(TransactionUndoOperation.Added, Nothing, transaction))
        End Sub

        Public Sub RecordUpdated(beforeTransaction As Transaction, afterTransaction As Transaction)
            ValidateSavedTransaction(beforeTransaction, NameOf(beforeTransaction))
            ValidateSavedTransaction(afterTransaction, NameOf(afterTransaction))

            If beforeTransaction.TransactionId <> afterTransaction.TransactionId Then
                Throw New ArgumentException("Updated transactions must have the same ID.", NameOf(afterTransaction))
            End If

            _undoEntries.Push(New TransactionUndoEntry(
                TransactionUndoOperation.Updated, beforeTransaction, afterTransaction))
        End Sub

        Public Sub RecordDeleted(transaction As Transaction)
            ValidateSavedTransaction(transaction, NameOf(transaction))
            _undoEntries.Push(New TransactionUndoEntry(TransactionUndoOperation.Deleted, transaction, Nothing))
        End Sub

        ''' <summary>Returns the latest entry without removing it, or Nothing if empty.</summary>
        Public Function PeekUndoEntry() As TransactionUndoEntry
            If _undoEntries.Count = 0 Then
                Return Nothing
            End If

            Return _undoEntries.Peek()
        End Function

        ''' <summary>Removes and returns the latest entry.</summary>
        Public Function PopUndoEntry() As TransactionUndoEntry
            If _undoEntries.Count = 0 Then
                Throw New InvalidOperationException("There are no transaction changes to undo.")
            End If

            Return _undoEntries.Pop()
        End Function

        Private Shared Sub ValidateSavedTransaction(transaction As Transaction, parameterName As String)
            If transaction Is Nothing Then
                Throw New ArgumentNullException(parameterName)
            End If

            If transaction.TransactionId <= 0 Then
                Throw New ArgumentException("The transaction must already be saved.", parameterName)
            End If
        End Sub
    End Class
End Namespace
