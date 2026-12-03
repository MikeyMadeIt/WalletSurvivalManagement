Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement.Algorithms
Imports WalletSurvivalManagement.DataStructures

''' <summary>
''' Business logic for income and expense transactions.
''' Enforces that a transaction's category matches its Type, that expenses never
''' push a wallet below zero, and that wallet balances stay in sync (the repository
''' performs the atomic balance update; this class never adjusts it directly).
''' </summary>
Public NotInheritable Class TransactionService

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Reading
    ' ------------------------------------------------------------------

    ''' <summary>Returns every transaction, newest first.</summary>
    Public Shared Function GetAllTransactions() As List(Of Transaction)
        ' Return a snapshot copy so callers cannot mutate the collection used by processing.
        Return BufferTransactions(TransactionRepository.GetAll()).GetAllTransactions()
    End Function

    ''' <summary>Returns the transaction with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetTransactionById(transactionId As Integer) As Transaction
        Return TransactionRepository.GetById(transactionId)
    End Function

    Public Shared Function GetTransactionsByWallet(walletId As Integer) As List(Of Transaction)
        Return TransactionRepository.GetByWallet(walletId)
    End Function

    Public Shared Function GetTransactionsByType(transactionType As String) As List(Of Transaction)
        Return TransactionRepository.GetByType(transactionType)
    End Function

    Public Shared Function GetTransactionsByCategory(categoryId As Integer) As List(Of Transaction)
        Return TransactionRepository.GetByCategory(categoryId)
    End Function

    Public Shared Function GetTransactionsByDateRange(startDate As DateTime, endDate As DateTime) As List(Of Transaction)
        Return TransactionRepository.GetByDateRange(startDate, endDate)
    End Function

    ''' <summary>Returns categories of the requested transaction type.</summary>
    Public Shared Function GetCategoriesByType(transactionType As String) As List(Of Category)
        Return CategoryRepository.GetByType(transactionType)
    End Function

    ''' <summary>Returns category names indexed by their IDs for display.</summary>
    Public Shared Function GetCategoryNames() As Dictionary(Of Integer, String)
        Dim names As New Dictionary(Of Integer, String)()
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeIncome)
            names(category.CategoryId) = category.Name
        Next
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeExpense)
            names(category.CategoryId) = category.Name
        Next
        Return names
    End Function

    ' ------------------------------------------------------------------
    ' Search / sort / group (pure logic; no database access)
    ' ------------------------------------------------------------------

    ''' <summary>Finds a transaction with this id in the given list, or returns Nothing.</summary>
    Public Shared Function SearchByTransactionId(transactions As IEnumerable(Of Transaction),
                                                 transactionId As Integer) As Transaction
        Return SearchingAlgorithm.LinearSearchByTransactionId(BufferTransactions(transactions), transactionId)
    End Function

    ''' <summary>Returns a sorted copy of the list, by amount.</summary>
    Public Shared Function SortByAmount(transactions As IEnumerable(Of Transaction),
                                        Optional ascending As Boolean = True) As List(Of Transaction)
        Return SortingAlgorithm.BubbleSortByAmount(BufferTransactions(transactions), ascending)
    End Function

    ''' <summary>Totals expenses by category id.</summary>
    Public Shared Function GroupExpensesByCategory(
            transactions As IEnumerable(Of Transaction)) As Dictionary(Of Integer, Long)
        Return ExpenseGroupingAlgorithm.GroupExpensesByCategory(BufferTransactions(transactions))
    End Function

    ''' <summary>Copies a retrieved transaction sequence into the assigned in-memory collection.</summary>
    Private Shared Function BufferTransactions(transactions As IEnumerable(Of Transaction)) As TransactionList
        If transactions Is Nothing Then Throw New ArgumentNullException(NameOf(transactions))

        Dim buffer As New TransactionList()
        For Each entry As Transaction In transactions
            buffer.AddTransaction(entry)
        Next
        Return buffer
    End Function

    ' ------------------------------------------------------------------
    ' Writing
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Records an income. The category must be an Income category.
    ''' Returns the new transaction id.
    ''' </summary>
    Public Shared Function RecordIncome(walletId As Integer,
                                        categoryId As Integer,
                                        amountCentavos As Long,
                                        description As String,
                                        Optional transactionDate As DateTime? = Nothing) As Integer
        Return RecordTransaction(walletId, categoryId, Transaction.TypeIncome,
                                 amountCentavos, description, transactionDate)
    End Function

    ''' <summary>
    ''' Records an expense. The category must be an Expense category and the wallet must
    ''' have at least amountCentavos available. Returns the new transaction id.
    ''' </summary>
    Public Shared Function RecordExpense(walletId As Integer,
                                         categoryId As Integer,
                                         amountCentavos As Long,
                                         description As String,
                                         Optional transactionDate As DateTime? = Nothing) As Integer
        Return RecordTransaction(walletId, categoryId, Transaction.TypeExpense,
                                 amountCentavos, description, transactionDate)
    End Function

    ''' <summary>
    ''' Updates an existing transaction. Re-validates everything that
    ''' RecordIncome / RecordExpense checks. The repository takes back the old effect
    ''' on the wallet and applies the new one atomically.
    ''' Returns False if the transaction does not exist.
    ''' </summary>
    Public Shared Function UpdateTransaction(entry As Transaction) As Boolean
        If entry Is Nothing Then
            Throw New ArgumentNullException(NameOf(entry))
        End If

        ValidateBasic(entry.WalletId, entry.AmountCentavos)
        ValidateType(entry.Type)
        ValidateDescription(entry.Description)

        Dim wallet As Wallet = RequireWallet(entry.WalletId)
        Dim category As Category = RequireCategory(entry.CategoryId)

        If category.Type <> entry.Type Then
            Throw New InvalidOperationException(
                $"The category '{category.Name}' is not a {entry.Type} category.")
        End If

        Dim existing As Transaction = TransactionRepository.GetById(entry.TransactionId)
        If existing Is Nothing Then
            Return False
        End If

        If IsSavingsContribution(existing.CategoryId) OrElse IsSavingsContribution(entry.CategoryId) Then
            Throw New InvalidOperationException(
                "Savings contribution transactions are managed by the Savings Goals menu and cannot be changed here.")
        End If

        ' Simulate the wallet balance after the repository reverses the old entry.
        Dim projectedBalance As Long = wallet.BalanceCentavos
        If existing.WalletId = entry.WalletId Then
            If existing.Type = Transaction.TypeIncome Then
                projectedBalance -= existing.AmountCentavos
            Else
                projectedBalance += existing.AmountCentavos
            End If
        End If

        If entry.Type = Transaction.TypeExpense AndAlso projectedBalance < entry.AmountCentavos Then
            Throw New InvalidOperationException("The wallet does not have enough money for this expense.")
        End If

        NormalizeInPlace(entry)
        Return TransactionRepository.Update(entry)
    End Function

    ''' <summary>
    ''' Deletes a transaction and reverses its effect on the wallet balance.
    ''' Returns False if the transaction does not exist.
    ''' </summary>
    Public Shared Function DeleteTransaction(transactionId As Integer) As Boolean
        Dim entry As Transaction = TransactionRepository.GetById(transactionId)
        If entry IsNot Nothing AndAlso IsSavingsContribution(entry.CategoryId) Then
            Throw New InvalidOperationException(
                "Savings contribution transactions are managed by the Savings Goals menu and cannot be deleted here.")
        End If

        Return TransactionRepository.Delete(transactionId)
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    Private Shared Function RecordTransaction(walletId As Integer,
                                              categoryId As Integer,
                                              transactionType As String,
                                              amountCentavos As Long,
                                              description As String,
                                              transactionDate As DateTime?) As Integer
        ValidateBasic(walletId, amountCentavos)
        ValidateType(transactionType)
        ValidateDescription(description)

        Dim wallet As Wallet = RequireWallet(walletId)
        Dim category As Category = RequireCategory(categoryId)

        If category.Type <> transactionType Then
            Throw New InvalidOperationException(
                $"The category '{category.Name}' is not a {transactionType} category.")
        End If

        If transactionType = Transaction.TypeExpense AndAlso wallet.BalanceCentavos < amountCentavos Then
            Throw New InvalidOperationException("The wallet does not have enough money for this expense.")
        End If

        Dim entry As New Transaction With {
            .WalletId = walletId,
            .CategoryId = categoryId,
            .Type = transactionType,
            .AmountCentavos = amountCentavos,
            .Description = If(description, String.Empty).Trim(),
            .TransactionDate = Normalize(transactionDate)
        }

        Return TransactionRepository.Add(entry)
    End Function

    Private Shared Sub ValidateBasic(walletId As Integer, amountCentavos As Long)
        If walletId <= 0 Then
            Throw New ArgumentException("A wallet must be selected.", NameOf(walletId))
        End If

        If amountCentavos <= 0L Then
            Throw New ArgumentException("The amount must be greater than zero.", NameOf(amountCentavos))
        End If
    End Sub

    Private Shared Sub ValidateType(transactionType As String)
        If transactionType <> Transaction.TypeIncome AndAlso transactionType <> Transaction.TypeExpense Then
            Throw New ArgumentException(
                $"Type must be '{Transaction.TypeIncome}' or '{Transaction.TypeExpense}'.", NameOf(transactionType))
        End If
    End Sub

    Private Shared Function RequireWallet(walletId As Integer) As Wallet
        Dim wallet As Wallet = WalletRepository.GetById(walletId)
        If wallet Is Nothing Then
            Throw New InvalidOperationException("The wallet does not exist.")
        End If
        Return wallet
    End Function

    Private Shared Function RequireCategory(categoryId As Integer) As Category
        Dim category As Category = CategoryRepository.GetById(categoryId)
        If category Is Nothing Then
            Throw New InvalidOperationException("The category does not exist.")
        End If
        Return category
    End Function

    Private Shared Function IsSavingsContribution(categoryId As Integer) As Boolean
        Dim category As Category = CategoryRepository.GetById(categoryId)
        Return category IsNot Nothing AndAlso
               String.Equals(category.Name, SavingsService.SavingsCategoryName, StringComparison.OrdinalIgnoreCase)
    End Function

    Private Shared Function Normalize(value As DateTime?) As DateTime
        If Not value.HasValue OrElse value.Value = DateTime.MinValue Then
            Return DateTime.Today
        End If

        If value.Value.Date > DateTime.Today Then
            Throw New ArgumentException("Transaction dates cannot be in the future.", NameOf(value))
        End If
        Return value.Value.Date
    End Function

    Private Shared Sub ValidateDescription(description As String)
        If If(description, String.Empty).Trim().Length > 500 Then
            Throw New ArgumentException("A description cannot exceed 500 characters.", NameOf(description))
        End If
    End Sub

    Private Shared Sub NormalizeInPlace(entry As Transaction)
        entry.Description = If(entry.Description, String.Empty).Trim()
        entry.TransactionDate = Normalize(entry.TransactionDate)
    End Sub

End Class
