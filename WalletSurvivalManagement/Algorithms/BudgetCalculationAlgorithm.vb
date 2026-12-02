Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace Algorithms
    '''Totals spending for a budget period.
    Public NotInheritable Class BudgetCalculationAlgorithm
        Private Sub New()
        End Sub

        Public Shared Function CalculateSpentCentavos(budget As Budget,
                                                      transactions As IEnumerable(Of Transaction)) As Long
            ValidateInputs(budget, transactions)

            Dim spentCentavos As Long = 0L
            For Each transaction As Transaction In transactions
                If transaction IsNot Nothing AndAlso
                   transaction.Type = Transaction.TypeExpense AndAlso
                   transaction.CategoryId = budget.CategoryId AndAlso
                   transaction.TransactionDate.Month = budget.BudgetMonth AndAlso
                   transaction.TransactionDate.Year = budget.BudgetYear Then
                    spentCentavos += transaction.AmountCentavos
                End If
            Next

            Return spentCentavos
        End Function

        '''Returns the amount left; it can be negative.
        Public Shared Function CalculateRemainingCentavos(budget As Budget,
                                                          transactions As IEnumerable(Of Transaction)) As Long
            Dim spentCentavos As Long = CalculateSpentCentavos(budget, transactions)
            Return budget.LimitCentavos - spentCentavos
        End Function

        '''Returns usage as a percentage.
        Public Shared Function CalculatePercentageUsed(budget As Budget,
                                                       transactions As IEnumerable(Of Transaction)) As Decimal
            Dim spentCentavos As Long = CalculateSpentCentavos(budget, transactions)
            Return CDec(spentCentavos) / CDec(budget.LimitCentavos) * 100D
        End Function

        Private Shared Sub ValidateInputs(budget As Budget, transactions As IEnumerable(Of Transaction))
            If budget Is Nothing Then
                Throw New ArgumentNullException(NameOf(budget))
            End If

            If budget.LimitCentavos <= 0 Then
                Throw New ArgumentException("The budget limit must be greater than zero.", NameOf(budget))
            End If

            If budget.BudgetMonth < 1 OrElse budget.BudgetMonth > 12 OrElse budget.BudgetYear < 1 Then
                Throw New ArgumentException("The budget must have a valid month and year.", NameOf(budget))
            End If

            If transactions Is Nothing Then
                Throw New ArgumentNullException(NameOf(transactions))
            End If
        End Sub
    End Class
End Namespace
