Option Strict On

Imports System.Collections.Generic

''' <summary>Console presentation for transaction entry, browsing and grouping.</summary>
Public NotInheritable Class TransactionHistoryView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("TRANSACTIONS", "Record income", "Record expense", "View transactions",
                                "Search by transaction ID", "Sort by amount", "Group expenses by category",
                                "Update transaction", "Delete transaction", "Back")
    End Sub

    Public Shared Sub DisplayBrowseMenu()
        ConsoleHelper.PrintMenu("VIEW TRANSACTIONS", "All transactions", "By wallet", "By type (income or expense)",
                                "By category", "By date range", "Back")
    End Sub

    Public Shared Sub DisplaySortMenu()
        ConsoleHelper.PrintMenu("SORT BY AMOUNT", "Lowest amount first", "Highest amount first")
    End Sub

    Public Shared Sub DisplayUpdateInstructions(transactionType As String)
        Console.WriteLine("Press Enter at a prompt to keep the current value. The type (" & transactionType & ") cannot be changed.")
    End Sub

    Public Shared Sub DisplayTransactions(transactions As List(Of Transaction),
                                          categoryNames As Dictionary(Of Integer, String),
                                          walletNames As Dictionary(Of Integer, String))
        ConsoleHelper.PrintTransactions(transactions, categoryNames, walletNames)
    End Sub

    Public Shared Sub DisplayExpenseGroups(totals As Dictionary(Of Integer, Long), categoryNames As Dictionary(Of Integer, String))
        ConsoleHelper.PrintHeader("EXPENSES BY CATEGORY")
        If totals Is Nothing OrElse totals.Count = 0 Then
            ConsoleHelper.PrintInfo("No expenses recorded yet.")
            Return
        End If
        Dim grandTotal As Long = 0L
        Console.WriteLine(ConsoleHelper.Fit("Category", 24) & "Total".PadLeft(20))
        Console.WriteLine(New String("-"c, 44))
        For Each pair As KeyValuePair(Of Integer, Long) In totals
            Console.WriteLine(ConsoleHelper.Fit(ConsoleHelper.LookupName(categoryNames, pair.Key, "Category"), 24) &
                              ConsoleHelper.FormatMoney(pair.Value).PadLeft(20))
            grandTotal += pair.Value
        Next
        Console.WriteLine(New String("-"c, 44))
        Console.WriteLine(ConsoleHelper.Fit("TOTAL", 24) & ConsoleHelper.FormatMoney(grandTotal).PadLeft(20))
    End Sub
End Class
