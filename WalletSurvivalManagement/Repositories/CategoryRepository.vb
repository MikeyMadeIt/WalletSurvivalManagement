Imports System
Imports System.Collections.Generic
Imports Microsoft.Data.Sqlite

''' <summary>
''' Database access for the Categories table (the default categories come from schema.sql).
''' Transactions and budgets refer to categories by CategoryId.
''' </summary>
Public NotInheritable Class CategoryRepository

    ' The column order here must match the indexes used in ReadCategory.
    Private Const SelectSql As String = "SELECT CategoryId, Name, Type FROM Categories"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Returns all categories, grouped by type and sorted by name.</summary>
    Public Shared Function GetAll() As List(Of Category)
        Dim categories As New List(Of Category)()

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " ORDER BY Type, Name"
                categories = ReadList(command)
            End Using
        End Using

        Return categories
    End Function

    ''' <summary>
    ''' Returns the categories of one type, sorted by name.
    ''' Use Transaction.TypeIncome or Transaction.TypeExpense.
    ''' </summary>
    Public Shared Function GetByType(categoryType As String) As List(Of Category)
        ValidateType(categoryType)

        Dim categories As New List(Of Category)()

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE Type = @type ORDER BY Name"
                command.Parameters.AddWithValue("@type", categoryType)
                categories = ReadList(command)
            End Using
        End Using

        Return categories
    End Function

    ''' <summary>Returns the category with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetById(categoryId As Integer) As Category
        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE CategoryId = @categoryId"
                command.Parameters.AddWithValue("@categoryId", categoryId)

                Dim found As List(Of Category) = ReadList(command)
                If found.Count > 0 Then
                    Return found(0)
                End If
            End Using
        End Using

        Return Nothing
    End Function

    ''' <summary>
    ''' Saves a new category, sets category.CategoryId and returns the new id.
    ''' Throws InvalidOperationException if the same name already exists for that type.
    ''' </summary>
    Public Shared Function Add(category As Category) As Integer
        If category Is Nothing Then
            Throw New ArgumentNullException(NameOf(category))
        End If

        If String.IsNullOrWhiteSpace(category.Name) Then
            Throw New ArgumentException("Category name cannot be empty.", NameOf(category))
        End If

        ValidateType(category.Type)

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText =
                        "INSERT INTO Categories (Name, Type) VALUES (@name, @type) RETURNING CategoryId"
                    command.Parameters.AddWithValue("@name", category.Name.Trim())
                    command.Parameters.AddWithValue("@type", category.Type)

                    category.CategoryId = Convert.ToInt32(command.ExecuteScalar())
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("UNIQUE constraint failed")
            Throw New InvalidOperationException(
                $"An {category.Type} category named '{category.Name.Trim()}' already exists.", ex)
        End Try

        Return category.CategoryId
    End Function

    ''' <summary>
    ''' Deletes a category (and its budgets). Returns False if it does not exist.
    ''' Throws InvalidOperationException if transactions still use the category.
    ''' </summary>
    Public Shared Function Delete(categoryId As Integer) As Boolean
        Dim deleted As Boolean = False

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText = "DELETE FROM Categories WHERE CategoryId = @categoryId"
                    command.Parameters.AddWithValue("@categoryId", categoryId)

                    deleted = command.ExecuteNonQuery() > 0
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException(
                "This category is used by existing transactions, so it cannot be deleted.", ex)
        End Try

        Return deleted
    End Function

    Private Shared Function ReadList(command As SqliteCommand) As List(Of Category)
        Dim categories As New List(Of Category)()

        Using reader As SqliteDataReader = command.ExecuteReader()
            While reader.Read()
                categories.Add(ReadCategory(reader))
            End While
        End Using

        Return categories
    End Function

    Private Shared Function ReadCategory(reader As SqliteDataReader) As Category
        Return New Category With {
            .CategoryId = reader.GetInt32(0),
            .Name = reader.GetString(1),
            .Type = reader.GetString(2)
        }
    End Function

    Private Shared Sub ValidateType(categoryType As String)
        If categoryType <> Transaction.TypeIncome AndAlso categoryType <> Transaction.TypeExpense Then
            Throw New ArgumentException(
                $"Type must be '{Transaction.TypeIncome}' or '{Transaction.TypeExpense}'.", NameOf(categoryType))
        End If
    End Sub

End Class