Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Transaction menu: record, view, search, sort, group, update, delete.</summary>
Public NotInheritable Class TransactionController

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    Public Shared Sub Run()
        Do
            TransactionHistoryView.DisplayMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 9)

            Try
                Select Case choice
                    Case 1 : RecordTransaction(Transaction.TypeIncome)
                    Case 2 : RecordTransaction(Transaction.TypeExpense)
                    Case 3 : ViewTransactionsMenu()
                    Case 4 : SearchById()
                    Case 5 : SortByAmount()
                    Case 6 : GroupExpensesByCategory()
                    Case 7 : UpdateTransaction()
                    Case 8 : DeleteTransaction()
                    Case 9 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    ' ------------------------------------------------------------------
    ' Record
    ' ------------------------------------------------------------------

    Private Shared Sub RecordTransaction(transactionType As String)
        If transactionType = Transaction.TypeIncome Then
            IncomeView.DisplayEntryTitle()
        Else
            ExpenseView.DisplayEntryTitle()
        End If

        Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
        If walletId = 0 Then
            Return
        End If

        Dim categoryId As Integer = ConsoleHelper.PickCategoryId(transactionType, TransactionService.GetCategoriesByType(transactionType))
        If categoryId = 0 Then
            Return
        End If

        Dim amount As Long
        Dim description As String = String.Empty
        Dim transactionDate As DateTime
        If transactionType = Transaction.TypeIncome Then
            IncomeView.ReadTransactionFields(amount, description, transactionDate)
        Else
            ExpenseView.ReadTransactionFields(amount, description, transactionDate)
        End If

        Dim newId As Integer
        If transactionType = Transaction.TypeIncome Then
            newId = TransactionService.RecordIncome(walletId, categoryId, amount, description, transactionDate)
        Else
            newId = TransactionService.RecordExpense(walletId, categoryId, amount, description, transactionDate)
        End If

        If transactionType = Transaction.TypeIncome Then
            IncomeView.DisplayRecorded(newId)
        Else
            ExpenseView.DisplayRecorded(newId)
        End If
    End Sub

    ' ------------------------------------------------------------------
    ' View
    ' ------------------------------------------------------------------

    Private Shared Sub ViewTransactionsMenu()
        TransactionHistoryView.DisplayBrowseMenu()

        Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

        Select Case choice
            Case 1
                DisplayTransactions(TransactionService.GetAllTransactions())

            Case 2
                Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
                If walletId <> 0 Then
                    DisplayTransactions(TransactionService.GetTransactionsByWallet(walletId))
                End If

            Case 3
                Dim transactionType As String = ConsoleHelper.ReadTransactionType()
                DisplayTransactions(TransactionService.GetTransactionsByType(transactionType))

            Case 4
                Dim transactionType As String = ConsoleHelper.ReadTransactionType()
                Dim categoryId As Integer = ConsoleHelper.PickCategoryId(transactionType, TransactionService.GetCategoriesByType(transactionType))
                If categoryId <> 0 Then
                    DisplayTransactions(TransactionService.GetTransactionsByCategory(categoryId))
                End If

            Case 5
                Dim startDate As DateTime
                Dim endDate As DateTime
                ConsoleHelper.ReadDateRange(startDate, endDate)
                DisplayTransactions(TransactionService.GetTransactionsByDateRange(startDate, endDate))

            Case 6
                Return
        End Select
    End Sub

    ' ------------------------------------------------------------------
    ' Search / sort / group
    ' ------------------------------------------------------------------

    Private Shared Sub SearchById()
        Dim transactionId As Integer = ConsoleHelper.ReadId("Transaction ID: ")
        Dim found As Transaction = TransactionService.SearchByTransactionId(
            TransactionService.GetAllTransactions(), transactionId)

        If found Is Nothing Then
            ConsoleHelper.PrintError("No transaction with ID " & transactionId.ToString() & " was found.")
            Return
        End If

        Dim result As New List(Of Transaction)()
        result.Add(found)
        DisplayTransactions(result)
    End Sub

    Private Shared Sub SortByAmount()
        TransactionHistoryView.DisplaySortMenu()
        Dim choice As Integer = ConsoleHelper.ReadChoice("Sort order: ", 1, 2)

        Dim sorted As List(Of Transaction) = TransactionService.SortByAmount(
            TransactionService.GetAllTransactions(), choice = 1)
        DisplayTransactions(sorted)
    End Sub

    Private Shared Sub GroupExpensesByCategory()
        Dim totals As Dictionary(Of Integer, Long) = TransactionService.GroupExpensesByCategory(
            TransactionService.GetAllTransactions())

        TransactionHistoryView.DisplayExpenseGroups(totals, TransactionService.GetCategoryNames())
    End Sub

    ' ------------------------------------------------------------------
    ' Update / delete
    ' ------------------------------------------------------------------

    Private Shared Sub UpdateTransaction()
        Dim transactionId As Integer = ConsoleHelper.ReadId("ID of the transaction to update: ")
        Dim entry As Transaction = TransactionService.GetTransactionById(transactionId)

        If entry Is Nothing Then
            ConsoleHelper.PrintError("No transaction with ID " & transactionId.ToString() & " was found.")
            Return
        End If

        Dim current As New List(Of Transaction)()
        current.Add(entry)
        DisplayTransactions(current)
        TransactionHistoryView.DisplayUpdateInstructions(entry.Type)

        If ConsoleHelper.Confirm("Change the wallet?") Then
            Dim walletId As Integer = ConsoleHelper.PickWalletId(WalletService.GetAllWallets())
            If walletId = 0 Then
                Return
            End If
            entry.WalletId = walletId
        End If

        If ConsoleHelper.Confirm("Change the category?") Then
            Dim categoryId As Integer = ConsoleHelper.PickCategoryId(entry.Type, TransactionService.GetCategoriesByType(entry.Type))
            If categoryId = 0 Then
                Return
            End If
            entry.CategoryId = categoryId
        End If

        Dim amount As Long = entry.AmountCentavos
        If ConsoleHelper.TryReadOptionalPesos("New amount in pesos [Enter = keep " &
                                              ConsoleHelper.FormatMoney(entry.AmountCentavos) & "]: ", False, amount) Then
            entry.AmountCentavos = amount
        End If

        Dim description As String = ConsoleHelper.ReadOptionalText("New description [Enter = keep, - = clear]: ")
        If description = "-" Then
            entry.Description = String.Empty
        ElseIf description.Length > 0 Then
            entry.Description = description
        End If

        Dim newDate As DateTime = entry.TransactionDate
        If ConsoleHelper.TryReadOptionalDate("New date (yyyy-MM-dd) [Enter = keep]: ", newDate) Then
            entry.TransactionDate = newDate
        End If

        If TransactionService.UpdateTransaction(entry) Then
            ConsoleHelper.PrintSuccess("Transaction updated.")
        Else
            ConsoleHelper.PrintError("That transaction was not found.")
        End If
    End Sub

    Private Shared Sub DeleteTransaction()
        Dim transactionId As Integer = ConsoleHelper.ReadId("ID of the transaction to delete: ")
        Dim entry As Transaction = TransactionService.GetTransactionById(transactionId)

        If entry Is Nothing Then
            ConsoleHelper.PrintError("No transaction with ID " & transactionId.ToString() & " was found.")
            Return
        End If

        Dim current As New List(Of Transaction)()
        current.Add(entry)
        DisplayTransactions(current)

        If Not ConsoleHelper.Confirm("Delete this transaction? The wallet balance will be adjusted") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If TransactionService.DeleteTransaction(transactionId) Then
            ConsoleHelper.PrintSuccess("Transaction deleted.")
        Else
            ConsoleHelper.PrintError("That transaction was not found.")
        End If
    End Sub

    Private Shared Sub DisplayTransactions(transactions As List(Of Transaction))
        TransactionHistoryView.DisplayTransactions(transactions,
            TransactionService.GetCategoryNames(), WalletService.GetWalletNames())
    End Sub

End Class
