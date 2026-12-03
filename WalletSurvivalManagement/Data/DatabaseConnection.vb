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

    ''' <summary>Stable per-user folder for the database so builds and project moves keep the same data.</summary>
    Public Shared ReadOnly Property DatabaseFolder As String
        Get
            Dim overrideFolder As String = Environment.GetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR")
            If Not String.IsNullOrWhiteSpace(overrideFolder) Then Return Path.GetFullPath(overrideFolder)

            Dim userDataFolder As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            If String.IsNullOrWhiteSpace(userDataFolder) Then
                userDataFolder = AppContext.BaseDirectory
            End If
            Return Path.Combine(userDataFolder, "WalletSurvivalManagement", "Database")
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
            MigrateLegacyDatabaseIfPresent()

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
                $"Could not open the database at '{DatabasePath}'. {ex.GetBaseException().Message}", ex)
        End Try
    End Function

    ''' <summary>
    ''' Copies the older output-folder database once, without overwriting any newer user database.
    ''' Sidecar files are copied too in case SQLite was using write-ahead logging.
    ''' </summary>
    Private Shared Sub MigrateLegacyDatabaseIfPresent()
        If Not String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR")) Then Return
        If File.Exists(DatabasePath) Then Return

        Dim legacyPath As String = Path.Combine(AppContext.BaseDirectory, "Database", DatabaseFileName)
        If String.Equals(Path.GetFullPath(legacyPath), Path.GetFullPath(DatabasePath), StringComparison.OrdinalIgnoreCase) _
           OrElse Not File.Exists(legacyPath) Then
            Return
        End If

        File.Copy(legacyPath, DatabasePath, False)
        For Each suffix As String In {"-wal", "-shm"}
            Dim legacySidecar As String = legacyPath & suffix
            If File.Exists(legacySidecar) Then
                File.Copy(legacySidecar, DatabasePath & suffix, False)
            End If
        Next
    End Sub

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
