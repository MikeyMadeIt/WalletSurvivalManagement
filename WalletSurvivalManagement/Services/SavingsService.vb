Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>
''' Business logic for savings goals.
''' Contributing to a goal also records an Expense in the "Savings" category so the
''' wallet balance goes down (SavingsRepository.AddContribution alone does not touch wallets).
''' </summary>
Public NotInheritable Class SavingsService

    ' Name of the default expense category created by Database/schema.sql.
    Public Const SavingsCategoryName As String = "Savings"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Reading
    ' ------------------------------------------------------------------

    ''' <summary>Returns all savings goals, oldest first.</summary>
    Public Shared Function GetAllGoals() As List(Of SavingsGoal)
        Return SavingsRepository.GetAll()
    End Function

    ''' <summary>Returns a goal with its progress numbers, or Nothing if it does not exist.</summary>
    Public Shared Function GetProgress(goalId As Integer) As SavingsProgress
        Dim goal As SavingsGoal = SavingsRepository.GetById(goalId)
        If goal Is Nothing Then
            Return Nothing
        End If

        Return BuildProgress(goal)
    End Function

    ''' <summary>Calculates display progress for goals already retrieved by the caller.</summary>
    Public Shared Function GetProgressForGoals(goals As IEnumerable(Of SavingsGoal)) As List(Of SavingsProgress)
        If goals Is Nothing Then Throw New ArgumentNullException(NameOf(goals))
        Dim result As New List(Of SavingsProgress)()

        For Each goal As SavingsGoal In goals
            result.Add(BuildProgress(goal))
        Next

        Return result
    End Function

    ' ------------------------------------------------------------------
    ' Writing
    ' ------------------------------------------------------------------

    ''' <summary>Creates a new goal (nothing saved yet) and returns its id.</summary>
    Public Shared Function CreateGoal(name As String, targetCentavos As Long) As Integer
        If String.IsNullOrWhiteSpace(name) Then
            Throw New ArgumentException("The goal name cannot be empty.", NameOf(name))
        End If

        If name.Trim().Length > 100 Then
            Throw New ArgumentException("The goal name cannot exceed 100 characters.", NameOf(name))
        End If

        If targetCentavos <= 0 Then
            Throw New ArgumentException("The target amount must be greater than zero.", NameOf(targetCentavos))
        End If

        Dim goal As New SavingsGoal With {
            .Name = name.Trim(),
            .TargetCentavos = targetCentavos,
            .SavedCentavos = 0L
        }

        Return SavingsRepository.Add(goal)
    End Function

    ''' <summary>Renames a goal and/or changes its target. Returns False if it does not exist.</summary>
    Public Shared Function UpdateGoal(goalId As Integer, name As String, targetCentavos As Long) As Boolean
        If String.IsNullOrWhiteSpace(name) Then
            Throw New ArgumentException("The goal name cannot be empty.", NameOf(name))
        End If

        If name.Trim().Length > 100 Then
            Throw New ArgumentException("The goal name cannot exceed 100 characters.", NameOf(name))
        End If

        If targetCentavos <= 0 Then
            Throw New ArgumentException("The target amount must be greater than zero.", NameOf(targetCentavos))
        End If

        Dim goal As SavingsGoal = SavingsRepository.GetById(goalId)
        If goal Is Nothing Then
            Return False
        End If

        goal.Name = name.Trim()
        goal.TargetCentavos = targetCentavos
        Return SavingsRepository.Update(goal)
    End Function

    ''' <summary>
    ''' Moves money from a wallet into a goal: records a "Savings" expense (which lowers the
    ''' wallet balance) and raises the goal's saved amount.
    ''' Throws InvalidOperationException if the goal, wallet or Savings category is missing,
    ''' or the wallet does not have enough money.
    ''' </summary>
    Public Shared Function Contribute(goalId As Integer, walletId As Integer,
                                      amountCentavos As Long) As SavingsProgress
        If amountCentavos <= 0 Then
            Throw New ArgumentException("The contribution must be greater than zero.", NameOf(amountCentavos))
        End If

        Dim goal As SavingsGoal = SavingsRepository.GetById(goalId)
        If goal Is Nothing Then
            Throw New InvalidOperationException("The savings goal does not exist.")
        End If

        Dim wallet As Wallet = WalletRepository.GetById(walletId)
        If wallet Is Nothing Then
            Throw New InvalidOperationException("The wallet does not exist.")
        End If

        If wallet.BalanceCentavos < amountCentavos Then
            Throw New InvalidOperationException("The wallet does not have enough money for this contribution.")
        End If

        Dim savingsCategory As Category = FindSavingsCategory()
        If savingsCategory Is Nothing Then
            Throw New InvalidOperationException("The """ & SavingsCategoryName & """ expense category was not found.")
        End If

        Dim expense As New Transaction With {
            .WalletId = walletId,
            .CategoryId = savingsCategory.CategoryId,
            .Type = Transaction.TypeExpense,
            .AmountCentavos = amountCentavos,
            .Description = "Savings: " & goal.Name,
            .TransactionDate = DateTime.Today
        }

        If Not SavingsRepository.AddContribution(goalId, amountCentavos, expense) Then
            Throw New InvalidOperationException("The savings goal no longer exists.")
        End If

        Return GetProgress(goalId)
    End Function

    ''' <summary>Deletes a goal. Money already moved out of wallets is NOT returned. False if missing.</summary>
    Public Shared Function DeleteGoal(goalId As Integer) As Boolean
        Return SavingsRepository.Delete(goalId)
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    Private Shared Function FindSavingsCategory() As Category
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeExpense)
            If String.Equals(category.Name, SavingsCategoryName, StringComparison.OrdinalIgnoreCase) Then
                Return category
            End If
        Next

        Return Nothing
    End Function

    Private Shared Function BuildProgress(goal As SavingsGoal) As SavingsProgress
        Dim remaining As Long = Math.Max(0L, goal.TargetCentavos - goal.SavedCentavos)
        Dim percent As Decimal = CDec(goal.SavedCentavos) / CDec(goal.TargetCentavos) * 100D

        Return New SavingsProgress With {
            .Goal = goal,
            .RemainingCentavos = remaining,
            .PercentSaved = Math.Round(percent, 2),
            .IsReached = goal.SavedCentavos >= goal.TargetCentavos
        }
    End Function

End Class

''' <summary>A savings goal plus its calculated progress. Not stored in the database.</summary>
Public Class SavingsProgress
    Public Property Goal As SavingsGoal
    Public Property RemainingCentavos As Long      ' never negative
    Public Property PercentSaved As Decimal        ' can pass 100
    Public Property IsReached As Boolean
End Class
