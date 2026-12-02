Imports System
Imports System.Collections.Generic
Imports Microsoft.Data.Sqlite

''' <summary>
''' Database access for the Budgets table: one spending limit per category per month.
''' How much has been SPENT against a budget is not stored; it is calculated from the
''' transactions (see TransactionRepository.GetByDateRange / GetByCategory).
''' </summary>
Public NotInheritable Class BudgetRepository

    ' The column order here must match the indexes used in ReadBudget.
    Private Const SelectSql As String =
        "SELECT BudgetId, CategoryId, LimitCentavos, BudgetMonth, BudgetYear FROM Budgets"

    Private Const OrderBySql As String = " ORDER BY BudgetYear DESC, BudgetMonth DESC, CategoryId"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Returns every budget, latest month first.</summary>
    Public Shared Function GetAll() As List(Of Budget)
        Dim result As List(Of Budget) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & OrderBySql
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>Returns the budget with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetById(budgetId As Integer) As Budget
        Dim result As List(Of Budget) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE BudgetId = @budgetId"
                command.Parameters.AddWithValue("@budgetId", budgetId)
                result = ReadList(command)
            End Using
        End Using

        If result.Count > 0 Then
            Return result(0)
        End If

        Return Nothing
    End Function

    ''' <summary>Returns all budgets of one month (month 1 - 12).</summary>
    Public Shared Function GetByMonth(month As Integer, year As Integer) As List(Of Budget)
        ValidateMonth(month, year)

        Dim result As List(Of Budget) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql &
                    " WHERE BudgetMonth = @month AND BudgetYear = @year" & OrderBySql
                command.Parameters.AddWithValue("@month", month)
                command.Parameters.AddWithValue("@year", year)
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>
    ''' Returns the budget of one category for one month, or Nothing if none was set.
    ''' Handy for checking "does this budget already exist?" before adding.
    ''' </summary>
    Public Shared Function GetByCategoryAndMonth(categoryId As Integer, month As Integer, year As Integer) As Budget
        ValidateMonth(month, year)

        Dim result As List(Of Budget) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql &
                    " WHERE CategoryId = @categoryId AND BudgetMonth = @month AND BudgetYear = @year"
                command.Parameters.AddWithValue("@categoryId", categoryId)
                command.Parameters.AddWithValue("@month", month)
                command.Parameters.AddWithValue("@year", year)
                result = ReadList(command)
            End Using
        End Using

        If result.Count > 0 Then
            Return result(0)
        End If

        Return Nothing
    End Function

    ''' <summary>
    ''' Saves a new budget, sets budget.BudgetId and returns the new id.
    ''' Throws InvalidOperationException if that category already has a budget for the month,
    ''' or if the category does not exist.
    ''' </summary>
    Public Shared Function Add(budget As Budget) As Integer
        ValidateBudget(budget)

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText =
                        "INSERT INTO Budgets (CategoryId, LimitCentavos, BudgetMonth, BudgetYear) " &
                        "VALUES (@categoryId, @limit, @month, @year) RETURNING BudgetId"
                    AddBudgetParameters(command, budget)

                    budget.BudgetId = Convert.ToInt32(command.ExecuteScalar())
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("UNIQUE constraint failed")
            Throw New InvalidOperationException("This category already has a budget for that month.", ex)
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException("The category of this budget does not exist.", ex)
        End Try

        Return budget.BudgetId
    End Function

    ''' <summary>
    ''' Changes an existing budget (matched by budget.BudgetId). Returns False if it does not exist.
    ''' Throws InvalidOperationException for a duplicate category/month or a missing category.
    ''' </summary>
    Public Shared Function Update(budget As Budget) As Boolean
        ValidateBudget(budget)

        Dim updated As Boolean = False

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText =
                        "UPDATE Budgets SET CategoryId = @categoryId, LimitCentavos = @limit, " &
                        "BudgetMonth = @month, BudgetYear = @year WHERE BudgetId = @budgetId"
                    AddBudgetParameters(command, budget)
                    command.Parameters.AddWithValue("@budgetId", budget.BudgetId)

                    updated = command.ExecuteNonQuery() > 0
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("UNIQUE constraint failed")
            Throw New InvalidOperationException("This category already has a budget for that month.", ex)
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException("The category of this budget does not exist.", ex)
        End Try

        Return updated
    End Function

    ''' <summary>Deletes a budget. Returns False if it does not exist.</summary>
    Public Shared Function Delete(budgetId As Integer) As Boolean
        Dim deleted As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = "DELETE FROM Budgets WHERE BudgetId = @budgetId"
                command.Parameters.AddWithValue("@budgetId", budgetId)

                deleted = command.ExecuteNonQuery() > 0
            End Using
        End Using

        Return deleted
    End Function

    Private Shared Sub AddBudgetParameters(command As SqliteCommand, budget As Budget)
        command.Parameters.AddWithValue("@categoryId", budget.CategoryId)
        command.Parameters.AddWithValue("@limit", budget.LimitCentavos)
        command.Parameters.AddWithValue("@month", budget.BudgetMonth)
        command.Parameters.AddWithValue("@year", budget.BudgetYear)
    End Sub

    Private Shared Function ReadList(command As SqliteCommand) As List(Of Budget)
        Dim result As New List(Of Budget)()

        Using reader As SqliteDataReader = command.ExecuteReader()
            While reader.Read()
                result.Add(ReadBudget(reader))
            End While
        End Using

        Return result
    End Function

    Private Shared Function ReadBudget(reader As SqliteDataReader) As Budget
        Return New Budget With {
            .BudgetId = reader.GetInt32(0),
            .CategoryId = reader.GetInt32(1),
            .LimitCentavos = reader.GetInt64(2),
            .BudgetMonth = reader.GetInt32(3),
            .BudgetYear = reader.GetInt32(4)
        }
    End Function

    Private Shared Sub ValidateMonth(month As Integer, year As Integer)
        If month < 1 OrElse month > 12 Then
            Throw New ArgumentException("The month must be between 1 and 12.", NameOf(month))
        End If

        If year < 1 Then
            Throw New ArgumentException("The year must be a positive number.", NameOf(year))
        End If
    End Sub

    Private Shared Sub ValidateBudget(budget As Budget)
        If budget Is Nothing Then
            Throw New ArgumentNullException(NameOf(budget))
        End If

        If budget.LimitCentavos <= 0 Then
            Throw New ArgumentException("The budget limit must be greater than zero.", NameOf(budget))
        End If

        ValidateMonth(budget.BudgetMonth, budget.BudgetYear)
    End Sub

End Class