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
        ConsoleHelper.PrintInfo("Press Enter at a prompt to keep the current value. The type (" & transactionType & ") cannot be changed.")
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
        Dim rows As New List(Of String())()
        For Each pair As KeyValuePair(Of Integer, Long) In totals
            rows.Add(New String() {ConsoleHelper.LookupName(categoryNames, pair.Key, "Category"),
                                   ConsoleHelper.FormatMoney(pair.Value)})
            grandTotal += pair.Value
        Next
        rows.Add(New String() {"TOTAL", ConsoleHelper.FormatMoney(grandTotal)})
        ConsoleHelper.PrintTable(New String() {"Category", "Total"}, rows, New Integer() {37, 21}, New Integer() {1})
    End Sub
End Class
