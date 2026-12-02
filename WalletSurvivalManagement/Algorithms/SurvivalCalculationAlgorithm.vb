Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace Algorithms
    '''Estimates daily expenses and survival time.
    Public NotInheritable Class SurvivalCalculationAlgorithm
        Private Sub New()
        End Sub

        '''Returns Nothing for an invalid period or missing history.
        Public Shared Function CalculateAverageDailyExpense(transactions As IEnumerable(Of Transaction),
                                                             startDate As DateTime,
                                                             endDate As DateTime) As Decimal?
            If transactions Is Nothing OrElse startDate.Date > endDate.Date Then
                Return Nothing
            End If

            Dim hasHistory As Boolean = False
            Dim totalExpenseCentavos As Decimal = 0D
            For Each transaction As Transaction In transactions
                If transaction IsNot Nothing AndAlso
                   transaction.TransactionDate.Date >= startDate.Date AndAlso
                   transaction.TransactionDate.Date <= endDate.Date Then
                    hasHistory = True
                    If transaction.Type = Transaction.TypeExpense Then
                        totalExpenseCentavos += CDec(transaction.AmountCentavos)
                    End If
                End If
            Next

            If Not hasHistory Then
                Return Nothing
            End If

            Dim numberOfDays As Integer = (endDate.Date - startDate.Date).Days + 1
            Return totalExpenseCentavos / CDec(numberOfDays)
        End Function

        '''Returns Nothing when an estimate cannot be calculated.
        Public Shared Function EstimateSurvivalDays(balanceCentavos As Long,
                                                    averageDailyExpenseCentavos As Decimal?) As Decimal?
            If Not averageDailyExpenseCentavos.HasValue OrElse averageDailyExpenseCentavos.Value <= 0D Then
                Return Nothing
            End If

            If balanceCentavos <= 0 Then
                Return 0D
            End If

            Return CDec(balanceCentavos) / averageDailyExpenseCentavos.Value
        End Function
    End Class
End Namespace
