Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement

Namespace Algorithms
    '''Sorts transactions by amount.
    Public NotInheritable Class SortingAlgorithm
        Private Sub New()
        End Sub

        '''Returns a sorted copy.
        Public Shared Function BubbleSortByAmount(transactions As IEnumerable(Of Transaction),
                                                  Optional ascending As Boolean = True) As List(Of Transaction)
            If transactions Is Nothing Then
                Throw New ArgumentNullException(NameOf(transactions))
            End If

            Dim sorted As New List(Of Transaction)(transactions)

            For index As Integer = 0 To sorted.Count - 1
                If sorted(index) Is Nothing Then
                    Throw New ArgumentException("The collection cannot contain Nothing transactions.", NameOf(transactions))
                End If
            Next

            For pass As Integer = 0 To sorted.Count - 2
                Dim swapped As Boolean = False

                For index As Integer = 0 To sorted.Count - pass - 2
                    Dim shouldSwap As Boolean
                    If ascending Then
                        shouldSwap = sorted(index).AmountCentavos > sorted(index + 1).AmountCentavos
                    Else
                        shouldSwap = sorted(index).AmountCentavos < sorted(index + 1).AmountCentavos
                    End If

                    If shouldSwap Then
                        Dim temporary As Transaction = sorted(index)
                        sorted(index) = sorted(index + 1)
                        sorted(index + 1) = temporary
                        swapped = True
                    End If
                Next

                If Not swapped Then
                    Exit For
                End If
            Next

            Return sorted
        End Function
    End Class
End Namespace
