Imports System
Imports System.IO
Imports Microsoft.Data.Sqlite

''' <summary>
''' Creates the database tables by running Database/schema.sql.
''' schema.sql is the single source of truth for the table design.
''' It is safe to call Initialize every time the app starts.
''' </summary>
Public NotInheritable Class DatabaseInitializer

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Where schema.sql is read from (copied next to the app by the .vbproj).</summary>
    Public Shared ReadOnly Property SchemaPath As String
        Get
            Return Path.Combine(AppContext.BaseDirectory, "Database", "schema.sql")
        End Get
    End Property

    ''' <summary>
    ''' Runs schema.sql against the database. All statements succeed together or not at all.
    ''' Throws FileNotFoundException if schema.sql is missing, and
    ''' InvalidOperationException if it cannot be read or executed.
    ''' </summary>
    Public Shared Sub Initialize()
        Dim script As String = ReadSchemaScript()

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                Try
                    Using command As SqliteCommand = connection.CreateCommand()
                        command.Transaction = dbTransaction
                        command.CommandText = script
                        command.ExecuteNonQuery()
                    End Using

                    dbTransaction.Commit()
                Catch ex As SqliteException
                    ' Nothing is saved: an uncommitted transaction is rolled back when it is disposed.
                    Throw New InvalidOperationException(
                        $"Could not create the database tables from '{SchemaPath}'. {ex.Message}", ex)
                End Try
            End Using
        End Using
    End Sub

    Private Shared Function ReadSchemaScript() As String
        If Not File.Exists(SchemaPath) Then
            Throw New FileNotFoundException(
                "schema.sql was not found next to the application. " &
                "Check that WalletSurvivalManagement.vbproj copies Database\schema.sql to the output folder.",
                SchemaPath)
        End If

        Dim script As String = String.Empty

        Try
            script = File.ReadAllText(SchemaPath)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Throw New InvalidOperationException($"Could not read '{SchemaPath}'. {ex.Message}", ex)
        End Try

        If String.IsNullOrWhiteSpace(script) Then
            Throw New InvalidOperationException($"'{SchemaPath}' is empty.")
        End If

        Return script
    End Function

End Class
