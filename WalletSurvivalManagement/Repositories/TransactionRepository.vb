Imports System
Imports System.Collections.Generic
Imports Microsoft.Data.Sqlite

''' <summary>
''' Database access for the Transactions table (income and expenses).
'''
''' Add, Update and Delete also adjust the wallet's BalanceCentavos in the SAME database
''' transaction (Income adds, Expense subtracts), so a record and its wallet balance can never
''' disagree. Callers must NOT change the wallet balance again themselves.
'''
''' This class only stores and fetches data. Totals, grouping, searching and sorting are done
''' by the Services / Algorithms on the lists returned here.
''' </summary>
Public NotInheritable Class TransactionRepository

    ' The column order here must match the indexes used in ReadTransaction.
    Private Const SelectSql As String =
        "SELECT TransactionId, WalletId, CategoryId, Type, AmountCentavos, Description, TransactionDate " &
        "FROM Transactions"

    Private Const OrderBySql As String = " ORDER BY TransactionDate DESC, TransactionId DESC"

    Private Const InsertSql As String =
        "INSERT INTO Transactions (WalletId, CategoryId, Type, AmountCentavos, Description, TransactionDate) " &
        "VALUES (@walletId, @categoryId, @type, @amount, @description, @transactionDate) " &
        "RETURNING TransactionId"

    Private Const UpdateSql As String =
        "UPDATE Transactions SET WalletId = @walletId, CategoryId = @categoryId, Type = @type, " &
        "AmountCentavos = @amount, Description = @description, TransactionDate = @transactionDate " &
        "WHERE TransactionId = @transactionId"

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Reading
    ' ------------------------------------------------------------------

    ''' <summary>Returns every transaction, newest first.</summary>
    Public Shared Function GetAll() As List(Of Transaction)
        Dim result As List(Of Transaction) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & OrderBySql
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>Returns the transaction with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetById(transactionId As Integer) As Transaction
        Dim result As Transaction = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            result = GetByIdInternal(connection, Nothing, transactionId)
        End Using

        Return result
    End Function

    ''' <summary>
    ''' Returns all income or all expense transactions, newest first.
    ''' Use Transaction.TypeIncome or Transaction.TypeExpense.
    ''' </summary>
    Public Shared Function GetByType(transactionType As String) As List(Of Transaction)
        ValidateType(transactionType)

        Dim result As List(Of Transaction) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE Type = @type" & OrderBySql
                command.Parameters.AddWithValue("@type", transactionType)
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>Returns the transactions of one category, newest first.</summary>
    Public Shared Function GetByCategory(categoryId As Integer) As List(Of Transaction)
        Dim result As List(Of Transaction) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE CategoryId = @categoryId" & OrderBySql
                command.Parameters.AddWithValue("@categoryId", categoryId)
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>Returns the transactions of one wallet, newest first.</summary>
    Public Shared Function GetByWallet(walletId As Integer) As List(Of Transaction)
        Dim result As List(Of Transaction) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                command.CommandText = SelectSql & " WHERE WalletId = @walletId" & OrderBySql
                command.Parameters.AddWithValue("@walletId", walletId)
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ''' <summary>
    ''' Returns the transactions from startDate to endDate, both days included, newest first.
    ''' (The time of day is ignored.)
    ''' </summary>
    Public Shared Function GetByDateRange(startDate As DateTime, endDate As DateTime) As List(Of Transaction)
        If startDate.Date > endDate.Date Then
            Throw New ArgumentException("The start date cannot be after the end date.", NameOf(startDate))
        End If

        Dim result As List(Of Transaction) = Nothing

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using command As SqliteCommand = connection.CreateCommand()
                ' Dates are saved as "yyyy-MM-dd" text, which sorts and compares correctly.
                command.CommandText = SelectSql &
                    " WHERE TransactionDate >= @startDate AND TransactionDate <= @endDate" & OrderBySql
                command.Parameters.AddWithValue("@startDate", DatabaseConnection.ToDbDate(startDate))
                command.Parameters.AddWithValue("@endDate", DatabaseConnection.ToDbDate(endDate))
                result = ReadList(command)
            End Using
        End Using

        Return result
    End Function

    ' ------------------------------------------------------------------
    ' Writing (each one also updates the wallet balance)
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Saves a new transaction and adds/subtracts its amount from the wallet balance.
    ''' Sets entry.TransactionId and returns the new id.
    ''' Throws InvalidOperationException if the wallet or category does not exist.
    ''' </summary>
    Public Shared Function Add(entry As Transaction) As Integer
        ValidateEntry(entry)

        Dim newId As Integer = 0

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                    newId = AddWithinTransaction(connection, dbTransaction, entry)

                    ' Nothing above is saved until this line; any error rolls everything back.
                    dbTransaction.Commit()
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException("The wallet or category of this transaction does not exist.", ex)
        End Try

        entry.TransactionId = newId
        Return newId
    End Function

    ''' <summary>Inserts a transaction and adjusts its wallet inside a caller-owned transaction.</summary>
    Friend Shared Function AddWithinTransaction(connection As SqliteConnection,
                                                dbTransaction As SqliteTransaction,
                                                entry As Transaction) As Integer
        ValidateEntry(entry)

        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = InsertSql
            AddEntryParameters(command, entry)
            Dim newId As Integer = Convert.ToInt32(command.ExecuteScalar())

            AdjustWalletBalance(connection, dbTransaction, entry.WalletId,
                                SignedAmount(entry.Type, entry.AmountCentavos))
            entry.TransactionId = newId
            Return newId
        End Using
    End Function

    ''' <summary>
    ''' Changes an existing transaction (matched by entry.TransactionId) and corrects the wallet
    ''' balance(s): the old effect is taken back and the new one applied.
    ''' Returns False if the transaction does not exist.
    ''' </summary>
    Public Shared Function Update(entry As Transaction) As Boolean
        ValidateEntry(entry)

        Dim updated As Boolean = False

        Try
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                    Dim existing As Transaction = GetByIdInternal(connection, dbTransaction, entry.TransactionId)

                    If existing IsNot Nothing Then
                        ' Take back what the old version did, then apply the new version.
                        AdjustWalletBalance(connection, dbTransaction, existing.WalletId,
                                            -SignedAmount(existing.Type, existing.AmountCentavos))
                        AdjustWalletBalance(connection, dbTransaction, entry.WalletId,
                                            SignedAmount(entry.Type, entry.AmountCentavos))

                        Using command As SqliteCommand = connection.CreateCommand()
                            command.Transaction = dbTransaction
                            command.CommandText = UpdateSql
                            AddEntryParameters(command, entry)
                            command.Parameters.AddWithValue("@transactionId", entry.TransactionId)
                            command.ExecuteNonQuery()
                        End Using

                        dbTransaction.Commit()
                        updated = True
                    End If
                End Using
            End Using
        Catch ex As SqliteException When ex.Message.Contains("FOREIGN KEY constraint failed")
            Throw New InvalidOperationException("The wallet or category of this transaction does not exist.", ex)
        End Try

        Return updated
    End Function

    ''' <summary>
    ''' Deletes a transaction and reverses its effect on the wallet balance.
    ''' Returns False if the transaction does not exist.
    ''' </summary>
    Public Shared Function Delete(transactionId As Integer) As Boolean
        Dim deleted As Boolean = False

        Using connection As SqliteConnection = DatabaseConnection.GetConnection()
            Using dbTransaction As SqliteTransaction = connection.BeginTransaction()
                Dim existing As Transaction = GetByIdInternal(connection, dbTransaction, transactionId)

                If existing IsNot Nothing Then
                    AdjustWalletBalance(connection, dbTransaction, existing.WalletId,
                                        -SignedAmount(existing.Type, existing.AmountCentavos))

                    Using command As SqliteCommand = connection.CreateCommand()
                        command.Transaction = dbTransaction
                        command.CommandText = "DELETE FROM Transactions WHERE TransactionId = @transactionId"
                        command.Parameters.AddWithValue("@transactionId", transactionId)
                        command.ExecuteNonQuery()
                    End Using

                    dbTransaction.Commit()
                    deleted = True
                End If
            End Using
        End Using

        Return deleted
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    ''' <summary>How much a transaction changes the wallet: +amount for income, -amount for expense.</summary>
    Private Shared Function SignedAmount(transactionType As String, amountCentavos As Long) As Long
        If transactionType = Transaction.TypeIncome Then
            Return amountCentavos
        End If

        Return -amountCentavos
    End Function

    ''' <summary>Adds changeCentavos (can be negative) to a wallet, inside the caller's database transaction.</summary>
    Friend Shared Sub AdjustWalletBalance(connection As SqliteConnection,
                                           dbTransaction As SqliteTransaction,
                                           walletId As Integer,
                                           changeCentavos As Long)
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText =
                "UPDATE Wallets SET BalanceCentavos = BalanceCentavos + @change " &
                "WHERE WalletId = @walletId AND BalanceCentavos + @change >= 0"
            command.Parameters.AddWithValue("@change", changeCentavos)
            command.Parameters.AddWithValue("@walletId", walletId)

            If command.ExecuteNonQuery() = 0 Then
                Using checkCommand As SqliteCommand = connection.CreateCommand()
                    checkCommand.Transaction = dbTransaction
                    checkCommand.CommandText = "SELECT COUNT(*) FROM Wallets WHERE WalletId = @walletId"
                    checkCommand.Parameters.AddWithValue("@walletId", walletId)
                    If Convert.ToInt32(checkCommand.ExecuteScalar()) = 0 Then
                        Throw New InvalidOperationException($"Wallet {walletId} does not exist.")
                    End If
                End Using

                Throw New InvalidOperationException("This transaction would make the wallet balance negative.")
            End If
        End Using
    End Sub

    Private Shared Function GetByIdInternal(connection As SqliteConnection,
                                            dbTransaction As SqliteTransaction,
                                            transactionId As Integer) As Transaction
        Using command As SqliteCommand = connection.CreateCommand()
            command.Transaction = dbTransaction
            command.CommandText = SelectSql & " WHERE TransactionId = @transactionId"
            command.Parameters.AddWithValue("@transactionId", transactionId)

            Dim found As List(Of Transaction) = ReadList(command)
            If found.Count > 0 Then
                Return found(0)
            End If
        End Using

        Return Nothing
    End Function

    Private Shared Sub AddEntryParameters(command As SqliteCommand, entry As Transaction)
        command.Parameters.AddWithValue("@walletId", entry.WalletId)
        command.Parameters.AddWithValue("@categoryId", entry.CategoryId)
        command.Parameters.AddWithValue("@type", entry.Type)
        command.Parameters.AddWithValue("@amount", entry.AmountCentavos)
        command.Parameters.AddWithValue("@description", If(entry.Description, String.Empty).Trim())
        command.Parameters.AddWithValue("@transactionDate", DatabaseConnection.ToDbDate(entry.TransactionDate))
    End Sub

    Private Shared Function ReadList(command As SqliteCommand) As List(Of Transaction)
        Dim result As New List(Of Transaction)()

        Using reader As SqliteDataReader = command.ExecuteReader()
            While reader.Read()
                result.Add(ReadTransaction(reader))
            End While
        End Using

        Return result
    End Function

    Private Shared Function ReadTransaction(reader As SqliteDataReader) As Transaction
        Return New Transaction With {
            .TransactionId = reader.GetInt32(0),
            .WalletId = reader.GetInt32(1),
            .CategoryId = reader.GetInt32(2),
            .Type = reader.GetString(3),
            .AmountCentavos = reader.GetInt64(4),
            .Description = reader.GetString(5),
            .TransactionDate = DatabaseConnection.FromDbDate(reader.GetString(6))
        }
    End Function

    Private Shared Sub ValidateType(transactionType As String)
        If transactionType <> Transaction.TypeIncome AndAlso transactionType <> Transaction.TypeExpense Then
            Throw New ArgumentException(
                $"Type must be '{Transaction.TypeIncome}' or '{Transaction.TypeExpense}'.", NameOf(transactionType))
        End If
    End Sub

    Private Shared Sub ValidateEntry(entry As Transaction)
        If entry Is Nothing Then
            Throw New ArgumentNullException(NameOf(entry))
        End If

        ValidateType(entry.Type)

        If entry.AmountCentavos <= 0 Then
            Throw New ArgumentException("The amount must be greater than zero.", NameOf(entry))
        End If
    End Sub

End Class
