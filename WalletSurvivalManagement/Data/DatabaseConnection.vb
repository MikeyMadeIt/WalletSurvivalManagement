Imports System
Imports System.Globalization
Imports System.IO
Imports Microsoft.Data.Sqlite

''' <summary>
''' Creates SQLite connections for the whole application.
''' Usage:  Using connection = DatabaseConnection.GetConnection() ... End Using
''' </summary>
Public NotInheritable Class DatabaseConnection

    Public Const DatabaseFileName As String = "WalletSurvival.db"

    ''' <summary>Format used for every date stored in the database.</summary>
    Public Const DbDateFormat As String = "yyyy-MM-dd"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Folder that holds the database file (and schema.sql) next to the compiled app.</summary>
    Public Shared ReadOnly Property DatabaseFolder As String
        Get
            Return Path.Combine(AppContext.BaseDirectory, "Database")
        End Get
    End Property

    ''' <summary>Full path of the SQLite database file.</summary>
    Public Shared ReadOnly Property DatabasePath As String
        Get
            Return Path.Combine(DatabaseFolder, DatabaseFileName)
        End Get
    End Property

    ''' <summary>
    ''' Opens a new connection (the file is created on first use) with foreign key
    ''' enforcement turned on. The caller must dispose it, normally with Using.
    ''' Throws InvalidOperationException (original error in InnerException) if it cannot be opened.
    ''' </summary>
    Public Shared Function GetConnection() As SqliteConnection
        Dim connection As SqliteConnection = Nothing

        Try
            Directory.CreateDirectory(DatabaseFolder)

            Dim builder As New SqliteConnectionStringBuilder()
            builder.DataSource = DatabasePath

            connection = New SqliteConnection(builder.ConnectionString)
            connection.Open()

            ' SQLite ignores foreign keys unless this is switched on for EACH connection.
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = "PRAGMA foreign_keys = ON;"
                command.ExecuteNonQuery()
            End Using

            Return connection
        Catch ex As Exception
            If connection IsNot Nothing Then
                connection.Dispose()
            End If

            Throw New InvalidOperationException(
                $"Could not open the database at '{DatabasePath}'. {ex.Message}", ex)
        End Try
    End Function

    ''' <summary>Converts a date to the text saved in the database ("yyyy-MM-dd").</summary>
    Public Shared Function ToDbDate(value As DateTime) As String
        Return value.ToString(DbDateFormat, CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Converts the text read from the database ("yyyy-MM-dd") back to a DateTime.</summary>
    Public Shared Function FromDbDate(text As String) As DateTime
        Dim result As DateTime

        If DateTime.TryParseExact(text, DbDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, result) Then
            Return result
        End If

        Throw New FormatException(
            $"'{text}' is not a valid database date. Expected format: {DbDateFormat}.")
    End Function

End Class