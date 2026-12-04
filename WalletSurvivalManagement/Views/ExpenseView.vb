Option Strict On

''' <summary>Console prompts and messages specific to recording expenses.</summary>
Public NotInheritable Class ExpenseView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayEntryTitle()
        ConsoleHelper.PrintHeader("RECORD EXPENSE")
    End Sub

    Public Shared Sub ReadTransactionFields(ByRef amountCentavos As Long,
                                            ByRef description As String,
                                            ByRef transactionDate As DateTime)
        amountCentavos = ConsoleHelper.ReadPesos("Amount in pesos: ", False)
        description = ConsoleHelper.ReadOptionalText("Description (optional): ")
        transactionDate = ConsoleHelper.ReadDateOrToday("Date")
    End Sub

    Public Shared Sub DisplayRecorded(transactionId As Integer)
        ConsoleHelper.PrintSuccess("Expense recorded (transaction ID " & transactionId.ToString() & ").")
    End Sub
End Class
