Imports System
Imports System.Collections.Generic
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
    ''' Returns False if the wallet does not exist.
    ''' </summary>
    Public Shared Function Delete(walletId As Integer) As Boolean
        Dim deleted As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = "DELETE FROM Wallets WHERE WalletId = @walletId"
                command.Parameters.AddWithValue("@walletId", walletId)

                deleted = command.ExecuteNonQuery() > 0
            End Using
        End Using

        Return deleted
    End Function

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