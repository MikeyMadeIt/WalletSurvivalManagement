Imports System
Imports System.Collections.Generic
Imports Microsoft.Data.Sqlite

''' <summary>
''' Database access for the SavingsGoals table.
''' SavedCentavos is the running total of contributions to a goal.
'''
''' AddContribution only changes the goal. It does NOT take money out of a wallet.
''' If a contribution should reduce the wallet, the Service also records an Expense
''' (for example in the "Savings" category) with TransactionRepository.Add.
''' </summary>
Public NotInheritable Class SavingsRepository

    ' The column order here must match the indexes used in ReadGoal.
    Private Const SelectSql As String =
        "SELECT GoalId, Name, TargetCentavos, SavedCentavos FROM SavingsGoals"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Returns all savings goals, oldest first.</summary>
    Public Shared Function GetAll() As List(Of SavingsGoal)
        Dim result As List(Of SavingsGoal) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " ORDER BY GoalId"
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>Returns the goal with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetById(goalId As Integer) As SavingsGoal
        Dim result As List(Of SavingsGoal) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE GoalId = @goalId"
                command.Parameters.AddWithValue("@goalId", goalId)
                result = ReadList(command)
            End Using
        End Using

        If result.Count > 0 Then
            Return result(0)
        End If

        Return Nothing
    End Function

    ''' <summary>Saves a new goal, sets goal.GoalId and returns the new id.</summary>
    Public Shared Function Add(goal As SavingsGoal) As Integer
        ValidateGoal(goal)

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText =
                    "INSERT INTO SavingsGoals (Name, TargetCentavos, SavedCentavos) " &
                    "VALUES (@name, @target, @saved) RETURNING GoalId"
                command.Parameters.AddWithValue("@name", goal.Name.Trim())
                command.Parameters.AddWithValue("@target", goal.TargetCentavos)
                command.Parameters.AddWithValue("@saved", goal.SavedCentavos)

                goal.GoalId = Convert.ToInt32(command.ExecuteScalar())
            End Using
        End Using

        Return goal.GoalId
    End Function

    ''' <summary>Changes a goal (matched by goal.GoalId). Returns False if it does not exist.</summary>
    Public Shared Function Update(goal As SavingsGoal) As Boolean
        ValidateGoal(goal)

        Dim updated As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText =
                    "UPDATE SavingsGoals SET Name = @name, TargetCentavos = @target, SavedCentavos = @saved " &
                    "WHERE GoalId = @goalId"
                command.Parameters.AddWithValue("@name", goal.Name.Trim())
                command.Parameters.AddWithValue("@target", goal.TargetCentavos)
                command.Parameters.AddWithValue("@saved", goal.SavedCentavos)
                command.Parameters.AddWithValue("@goalId", goal.GoalId)

                updated = command.ExecuteNonQuery() > 0
            End Using
        End Using

        Return updated
    End Function

    ''' <summary>
    ''' Adds a contribution, its expense record, and the wallet debit as one atomic operation.
    ''' No part is saved if the goal or wallet update fails.
    ''' </summary>
    Public Shared Function AddContribution(goalId As Integer, amountCentavos As Long,
                                           expense As Transaction) As Boolean
        If amountCentavos <= 0 Then
            Throw New ArgumentException("The contribution must be greater than zero.", NameOf(amountCentavos))
        End If
        If expense Is Nothing Then
            Throw New ArgumentNullException(NameOf(expense))
        End If
        If expense.Type <> Transaction.TypeExpense OrElse expense.AmountCentavos <> amountCentavos Then
            Throw New ArgumentException("The savings expense must match the contribution amount.", NameOf(expense))
        End If

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                    Using command As SqliteCommand = connection.CreateCommand()
                        command.Transaction = dbTransaction
                        command.CommandText =
                            "UPDATE SavingsGoals SET SavedCentavos = SavedCentavos + @amount WHERE GoalId = @goalId"
                        command.Parameters.AddWithValue("@amount", amountCentavos)
                        command.Parameters.AddWithValue("@goalId", goalId)
                        If command.ExecuteNonQuery() = 0 Then
                            Return False
                        End If
                    End Using

                    TransactionRepository.AddWithinTransaction(connection, dbTransaction, expense)
                    dbTransaction.Commit()
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException("The wallet or Savings category for this contribution does not exist.", ex)
        End Try

        Return True
    End Function

    ''' <summary>Deletes a goal. Returns False if it does not exist.</summary>
    Public Shared Function Delete(goalId As Integer) As Boolean
        Dim deleted As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = "DELETE FROM SavingsGoals WHERE GoalId = @goalId"
                command.Parameters.AddWithValue("@goalId", goalId)

                deleted = command.ExecuteNonQuery() > 0
            End Using
        End Using

        Return deleted
    End Function

    Private Shared Function ReadList(command As SqliteCommand) As List(Of SavingsGoal)
        Dim result As New List(Of SavingsGoal)()

        Using reader As SqliteDataReader = command.ExecuteReader()
            While reader.Read()
                result.Add(ReadGoal(reader))
            End While
        End Using

        Return result
    End Function

    Private Shared Function ReadGoal(reader As SqliteDataReader) As SavingsGoal
        Return New SavingsGoal With {
            .GoalId = reader.GetInt32(0),
            .Name = reader.GetString(1),
            .TargetCentavos = reader.GetInt64(2),
            .SavedCentavos = reader.GetInt64(3)
        }
    End Function

    Private Shared Sub ValidateGoal(goal As SavingsGoal)
        If goal Is Nothing Then
            Throw New ArgumentNullException(NameOf(goal))
        End If

        If String.IsNullOrWhiteSpace(goal.Name) Then
            Throw New ArgumentException("The goal name cannot be empty.", NameOf(goal))
        End If

        If goal.TargetCentavos <= 0 Then
            Throw New ArgumentException("The target amount must be greater than zero.", NameOf(goal))
        End If

        If goal.SavedCentavos < 0 Then
            Throw New ArgumentException("The saved amount cannot be negative.", NameOf(goal))
        End If
    End Sub

End Class
