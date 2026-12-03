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
            ShowMenu()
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

    Private Shared Sub ShowMenu()
        ConsoleHelper.PrintHeader("TRANSACTIONS")
        Console.WriteLine("1. Record income")
        Console.WriteLine("2. Record expense")
        Console.WriteLine("3. View transactions")
        Console.WriteLine("4. Search by transaction ID")
        Console.WriteLine("5. Sort by amount")
        Console.WriteLine("6. Group expenses by category")
        Console.WriteLine("7. Update transaction")
        Console.WriteLine("8. Delete transaction")
        Console.WriteLine("9. Back")
    End Sub

    ' ------------------------------------------------------------------
    ' Record
    ' ------------------------------------------------------------------

    Private Shared Sub RecordTransaction(transactionType As String)
        ConsoleHelper.PrintHeader("RECORD " & transactionType.ToUpperInvariant())

        Dim walletId As Integer = ConsoleHelper.PickWalletId()
        If walletId = 0 Then
            Return
        End If

        Dim categoryId As Integer = ConsoleHelper.PickCategoryId(transactionType)
        If categoryId = 0 Then
            Return
        End If

        Dim amount As Long = ConsoleHelper.ReadPesos("Amount in pesos: ", False)
        Dim description As String = ConsoleHelper.ReadOptionalText("Description (optional): ")
        Dim transactionDate As DateTime = ConsoleHelper.ReadDateOrToday("Date")

        Dim newId As Integer
        If transactionType = Transaction.TypeIncome Then
            newId = TransactionService.RecordIncome(walletId, categoryId, amount, description, transactionDate)
        Else
            newId = TransactionService.RecordExpense(walletId, categoryId, amount, description, transactionDate)
        End If

        ConsoleHelper.PrintInfo(transactionType & " recorded (transaction ID " & newId.ToString() & ").")
    End Sub

    ' ------------------------------------------------------------------
    ' View
    ' ------------------------------------------------------------------

    Private Shared Sub ViewTransactionsMenu()
        ConsoleHelper.PrintHeader("VIEW TRANSACTIONS")
        Console.WriteLine("1. All transactions")
        Console.WriteLine("2. By wallet")
        Console.WriteLine("3. By type (income or expense)")
        Console.WriteLine("4. By category")
        Console.WriteLine("5. By date range")
        Console.WriteLine("6. Back")

        Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 6)

        Select Case choice
            Case 1
                ConsoleHelper.PrintTransactions(TransactionService.GetAllTransactions())

            Case 2
                Dim walletId As Integer = ConsoleHelper.PickWalletId()
                If walletId <> 0 Then
                    ConsoleHelper.PrintTransactions(TransactionService.GetTransactionsByWallet(walletId))
                End If

            Case 3
                Dim transactionType As String = ConsoleHelper.ReadTransactionType()
                ConsoleHelper.PrintTransactions(TransactionService.GetTransactionsByType(transactionType))

            Case 4
                Dim transactionType As String = ConsoleHelper.ReadTransactionType()
                Dim categoryId As Integer = ConsoleHelper.PickCategoryId(transactionType)
                If categoryId <> 0 Then
                    ConsoleHelper.PrintTransactions(TransactionService.GetTransactionsByCategory(categoryId))
                End If

            Case 5
                Dim startDate As DateTime
                Dim endDate As DateTime
                ConsoleHelper.ReadDateRange(startDate, endDate)
                ConsoleHelper.PrintTransactions(TransactionService.GetTransactionsByDateRange(startDate, endDate))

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
        ConsoleHelper.PrintTransactions(result)
    End Sub

    Private Shared Sub SortByAmount()
        Console.WriteLine("1. Lowest amount first")
        Console.WriteLine("2. Highest amount first")
        Dim choice As Integer = ConsoleHelper.ReadChoice("Sort order: ", 1, 2)

        Dim sorted As List(Of Transaction) = TransactionService.SortByAmount(
            TransactionService.GetAllTransactions(), choice = 1)
        ConsoleHelper.PrintTransactions(sorted)
    End Sub

    Private Shared Sub GroupExpensesByCategory()
        Dim totals As Dictionary(Of Integer, Long) = TransactionService.GroupExpensesByCategory(
            TransactionService.GetAllTransactions())

        ConsoleHelper.PrintHeader("EXPENSES BY CATEGORY")
        If totals.Count = 0 Then
            ConsoleHelper.PrintInfo("No expenses recorded yet.")
            Return
        End If

        Dim names As Dictionary(Of Integer, String) = ConsoleHelper.GetCategoryNames()
        Dim grandTotal As Long = 0L

        Console.WriteLine(ConsoleHelper.Fit("Category", 24) & "Total".PadLeft(20))
        Console.WriteLine(New String("-"c, 44))
        For Each pair As KeyValuePair(Of Integer, Long) In totals
            Console.WriteLine(ConsoleHelper.Fit(ConsoleHelper.LookupName(names, pair.Key, "Category"), 24) &
                              ConsoleHelper.FormatMoney(pair.Value).PadLeft(20))
            grandTotal += pair.Value
        Next
        Console.WriteLine(New String("-"c, 44))
        Console.WriteLine(ConsoleHelper.Fit("TOTAL", 24) & ConsoleHelper.FormatMoney(grandTotal).PadLeft(20))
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
        ConsoleHelper.PrintTransactions(current)
        Console.WriteLine("Press Enter at a prompt to keep the current value. The type (" & entry.Type & ") cannot be changed.")

        If ConsoleHelper.Confirm("Change the wallet?") Then
            Dim walletId As Integer = ConsoleHelper.PickWalletId()
            If walletId = 0 Then
                Return
            End If
            entry.WalletId = walletId
        End If

        If ConsoleHelper.Confirm("Change the category?") Then
            Dim categoryId As Integer = ConsoleHelper.PickCategoryId(entry.Type)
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
            ConsoleHelper.PrintInfo("Transaction updated.")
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
        ConsoleHelper.PrintTransactions(current)

        If Not ConsoleHelper.Confirm("Delete this transaction? The wallet balance will be adjusted") Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If TransactionService.DeleteTransaction(transactionId) Then
            ConsoleHelper.PrintInfo("Transaction deleted.")
        Else
            ConsoleHelper.PrintError("That transaction was not found.")
        End If
    End Sub

End Class