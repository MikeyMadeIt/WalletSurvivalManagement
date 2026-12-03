Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports Microsoft.Data.Sqlite

''' <summary>
''' Database access for the Wallets table. Only reads and writes data: no business rules.
''' The wallet balance is changed automatically by TransactionRepository when a
''' transaction is added, edited or deleted, so do not adjust it again elsewhere.
''' </summary>
Public NotInheritable Class WalletRepository

    ' The column order here must match the indexes used in ReadWallet.
    Private Const SelectSql As String = "SELECT WalletId, Name, BalanceCentavos FROM Wallets"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ''' <summary>Returns all wallets, oldest first.</summary>
    Public Shared Function GetAll() As List(Of Wallet)
        Dim wallets As New List(Of Wallet)()

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " ORDER BY WalletId"

                Using reader As SqliteDataReader = command.ExecuteReader()
                    While reader.Read()
                        wallets.Add(ReadWallet(reader))
                    End While
                End Using
            End Using
        End Using

        Return wallets
    End Function

    ''' <summary>Returns the wallet with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetById(walletId As Integer) As Wallet
        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE WalletId = @walletId"
                command.Parameters.AddWithValue("@walletId", walletId)

                Using reader As SqliteDataReader = command.ExecuteReader()
                    If reader.Read() Then
                        Return ReadWallet(reader)
                    End If
                End Using
            End Using
        End Using

        Return Nothing
    End Function

    ''' <summary>
    ''' Saves a new wallet (BalanceCentavos is its starting balance), sets wallet.WalletId
    ''' and returns the new id.
    ''' </summary>
    Public Shared Function Add(wallet As Wallet) As Integer
        ValidateWallet(wallet)

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText =
                    "INSERT INTO Wallets (Name, BalanceCentavos) VALUES (@name, @balance) RETURNING WalletId"
                command.Parameters.AddWithValue("@name", wallet.Name.Trim())
                command.Parameters.AddWithValue("@balance", wallet.BalanceCentavos)

                wallet.WalletId = Convert.ToInt32(command.ExecuteScalar())
            End Using
        End Using

        Return wallet.WalletId
    End Function

    ''' <summary>
    ''' Changes a wallet's name and balance. Returns False if the wallet does not exist.
    ''' Setting the balance here is a manual correction; normal income and expenses
    ''' change it through TransactionRepository.
    ''' </summary>
    Public Shared Function Update(wallet As Wallet) As Boolean
        ValidateWallet(wallet)

        Dim updated As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText =
                    "UPDATE Wallets SET Name = @name, BalanceCentavos = @balance WHERE WalletId = @walletId"
                command.Parameters.AddWithValue("@name", wallet.Name.Trim())
                command.Parameters.AddWithValue("@balance", wallet.BalanceCentavos)
                command.Parameters.AddWithValue("@walletId", wallet.WalletId)

                updated = command.ExecuteNonQuery() > 0
            End Using
        End Using

        Return updated
    End Function

    ''' <summary>
    ''' Deletes a wallet AND all of its transactions (cascade in schema.sql).
    ''' Before deleting, backs up the database. Remaining wallet IDs are then
    ''' resequenced from 1 and their transaction references are changed atomically.
    ''' </summary>
    Public Shared Function Delete(walletId As Integer) As Boolean
        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using existsCommand As SqliteCommand = connection.CreateCommand()
                existsCommand.CommandText = "SELECT 1 FROM Wallets WHERE WalletId = @walletId"
                existsCommand.Parameters.AddWithValue("@walletId", walletId)
                If existsCommand.ExecuteScalar() Is Nothing Then Return False
            End Using

            CreatePreDeleteBackup(connection, "before-wallet-delete")

            Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.Transaction = dbTransaction
                    command.CommandText = "DELETE FROM Wallets WHERE WalletId = @walletId"
                    command.Parameters.AddWithValue("@walletId", walletId)
                    If command.ExecuteNonQuery() = 0 Then Return False
                End Using

                ResequenceWalletIds(connection, dbTransaction)
                dbTransaction.Commit()
                Return True
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Repairs wallet ID gaps left by older application versions. Existing IDs and
    ''' transaction references are backed up and updated together only when needed.
    ''' </summary>
    Public Shared Sub NormalizeIdsIfNeeded()
        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Dim walletIds As New List(Of Integer)()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = "SELECT WalletId FROM Wallets ORDER BY WalletId"
                Using reader As SqliteDataReader = command.ExecuteReader()
                    While reader.Read()
                        walletIds.Add(reader.GetInt32(0))
                    End While
                End Using
            End Using

            Dim needsResequencing As Boolean = False
            For index As Integer = 0 To walletIds.Count - 1
                If walletIds(index) <> index + 1 Then
                    needsResequencing = True
                    Exit For
                End If
            Next
            If Not needsResequencing Then Return

            CreatePreDeleteBackup(connection, "before-wallet-id-resequence")
            Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                ResequenceWalletIds(connection, dbTransaction)
                dbTransaction.Commit()
            End Using
        End Using
    End Sub

    ''' <summary>Copies a consistent pre-mutation database snapshot into the Backups folder.</summary>
    Private Shared Sub CreatePreDeleteBackup(connection As SqliteConnection, backupReason As String)
        Dim backupFolder As String = Path.Combine(DatabaseConnection.DatabaseFolder, "Backups")
        Directory.CreateDirectory(backupFolder)

        Dim backupName As String = "WalletSurvival-" & backupReason & "-" &
                                   Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) & ".db"
        Dim backupPath As String = Path.Combine(backupFolder, backupName)
        Dim builder As New SqliteConnectionStringBuilder With {.DataSource = backupPath}

        Using backupConnection As New SqliteConnection(builder.ConnectionString)
            backupConnection.Open()
            connection.BackupDatabase(backupConnection)
        End Using
    End Sub

    ''' <summary>
    ''' Moves primary keys through unused negative values to avoid collisions while
    ''' preserving Transactions.WalletId references under deferred FK checking.
    ''' </summary>
    Private Shared Sub ResequenceWalletIds(connection As SqliteConnection,
                                           dbTransaction As SqliteTransaction)
        ExecuteInTransaction(connection, dbTransaction, "PRAGMA defer_foreign_keys = ON;")

        Dim oldIds As New List(Of Integer)()
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = "SELECT WalletId FROM Wallets ORDER BY WalletId"
            Using reader As SqliteDataReader = command.ExecuteReader()
                While reader.Read()
                    oldIds.Add(reader.GetInt32(0))
                End While
            End Using
        End Using

        For index As Integer = 0 To oldIds.Count - 1
            Dim temporaryId As Integer = -(index + 1)
            UpdateId(connection, dbTransaction, "Transactions", "WalletId", oldIds(index), temporaryId)
            UpdateId(connection, dbTransaction, "Wallets", "WalletId", oldIds(index), temporaryId)
        Next

        For index As Integer = 0 To oldIds.Count - 1
            Dim temporaryId As Integer = -(index + 1)
            Dim newId As Integer = index + 1
            UpdateId(connection, dbTransaction, "Wallets", "WalletId", temporaryId, newId)
            UpdateId(connection, dbTransaction, "Transactions", "WalletId", temporaryId, newId)
        Next

        ResetWalletSequence(connection, dbTransaction, oldIds.Count)
        EnsureForeignKeysAreValid(connection, dbTransaction)
    End Sub

    Private Shared Sub UpdateId(connection As SqliteConnection, dbTransaction As SqliteTransaction,
                                tableName As String, idColumn As String, oldId As Integer, newId As Integer)
        ' Names are fixed internal constants; values are always parameters.
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = "UPDATE " & tableName & " SET " & idColumn & " = @newId WHERE " & idColumn & " = @oldId"
            command.Parameters.AddWithValue("@newId", newId)
            command.Parameters.AddWithValue("@oldId", oldId)
            command.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub ResetWalletSequence(connection As SqliteConnection,
                                           dbTransaction As SqliteTransaction,
                                           walletCount As Integer)
        ExecuteInTransaction(connection, dbTransaction, "DELETE FROM sqlite_sequence WHERE name = 'Wallets';")
        If walletCount = 0 Then Return

        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = "INSERT INTO sqlite_sequence (name, seq) VALUES ('Wallets', @sequence)"
            command.Parameters.AddWithValue("@sequence", walletCount)
            command.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub EnsureForeignKeysAreValid(connection As SqliteConnection,
                                                  dbTransaction As SqliteTransaction)
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = "PRAGMA foreign_key_check"
            Using reader As SqliteDataReader = command.ExecuteReader()
                If reader.Read() Then
                    Throw New InvalidOperationException("Wallet ID resequencing would break a database relationship.")
                End If
            End Using
        End Using
    End Sub

    Private Shared Sub ExecuteInTransaction(connection As SqliteConnection,
                                             dbTransaction As SqliteTransaction,
                                             sql As String)
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = sql
            command.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Function ReadWallet(reader As SqliteDataReader) As Wallet
        Return New Wallet With {
            .WalletId = reader.GetInt32(0),
            .Name = reader.GetString(1),
            .BalanceCentavos = reader.GetInt64(2)
        }
    End Function

    Private Shared Sub ValidateWallet(wallet As Wallet)
        If wallet Is Nothing Then
            Throw New ArgumentNullException(NameOf(wallet))
        End If

        If String.IsNullOrWhiteSpace(wallet.Name) Then
            Throw New ArgumentException("Wallet name cannot be empty.", NameOf(wallet))
        End If
    End Sub

End Class
