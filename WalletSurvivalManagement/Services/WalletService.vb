Option Strict On

Imports System
Imports System.Collections.Generic
Imports WalletSurvivalManagement.Algorithms

''' <summary>
''' Business logic for wallets. A wallet's balance is only changed by
''' TransactionRepository (when transactions are added, edited or deleted) or,
''' for corrections only, by UpdateWallet here. Rules live in this class, not in
''' the repository or the UI.
''' </summary>
Public NotInheritable Class WalletService

    Private Sub New()
        ' Only shared members: nothing to create.
    End Sub

    ' ------------------------------------------------------------------
    ' Reading
    ' ------------------------------------------------------------------

    ''' <summary>Returns all wallets, oldest first.</summary>
    Public Shared Function GetAllWallets() As List(Of Wallet)
        Return WalletRepository.GetAll()
    End Function

    ''' <summary>Repairs wallet ID gaps from older versions while preserving transaction links.</summary>
    Public Shared Sub NormalizeWalletIds()
        WalletRepository.NormalizeIdsIfNeeded()
    End Sub

    ''' <summary>Returns wallet names indexed by ID for transaction display.</summary>
    Public Shared Function GetWalletNames() As Dictionary(Of Integer, String)
        Dim names As New Dictionary(Of Integer, String)()
        For Each wallet As Wallet In WalletRepository.GetAll()
            names(wallet.WalletId) = wallet.Name
        Next
        Return names
    End Function

    ''' <summary>Returns the wallet with this id, or Nothing if it does not exist.</summary>
    Public Shared Function GetWalletById(walletId As Integer) As Wallet
        Return WalletRepository.GetById(walletId)
    End Function

    ''' <summary>Sum of every wallet's balance, in centavos.</summary>
    Public Shared Function GetTotalBalanceCentavos() As Long
        Dim total As Long = 0L

        For Each wallet As Wallet In WalletRepository.GetAll()
            total += wallet.BalanceCentavos
        Next

        Return total
    End Function

    ''' <summary>
    ''' Estimated number of days the wallet can keep spending at its average daily
    ''' expense between startDate and endDate (inclusive).
    ''' Returns Nothing when the wallet has no history in the range or the average
    ''' daily expense is zero. Throws InvalidOperationException if the wallet
    ''' does not exist.
    ''' </summary>
    Public Shared Function GetSurvivalEstimateDays(walletId As Integer,
                                                   startDate As DateTime,
                                                   endDate As DateTime) As Decimal?
        Dim wallet As Wallet = WalletRepository.GetById(walletId)
        If wallet Is Nothing Then
            Throw New InvalidOperationException("The wallet does not exist.")
        End If

        Dim history As List(Of Transaction) = TransactionRepository.GetByWallet(walletId)
        Dim averageDaily As Decimal? =
            SurvivalCalculationAlgorithm.CalculateAverageDailyExpense(history, startDate, endDate)

        Return SurvivalCalculationAlgorithm.EstimateSurvivalDays(wallet.BalanceCentavos, averageDaily)
    End Function

    ' ------------------------------------------------------------------
    ' Writing
    ' ------------------------------------------------------------------

    ''' <summary>
    ''' Creates a wallet with an optional starting balance (zero or more).
    ''' Returns the new wallet id.
    ''' </summary>
    Public Shared Function CreateWallet(name As String, initialBalanceCentavos As Long) As Integer
        ValidateName(name)
        If initialBalanceCentavos < 0L Then
            Throw New ArgumentException("The starting balance cannot be negative.", NameOf(initialBalanceCentavos))
        End If

        Dim wallet As New Wallet With {
            .Name = name.Trim(),
            .BalanceCentavos = initialBalanceCentavos
        }

        Return WalletRepository.Add(wallet)
    End Function

    ''' <summary>
    ''' Corrects a wallet's name and balance. This is for manual corrections only —
    ''' normal income and expenses must go through TransactionService so that the
    ''' balance stays in sync with the transaction records.
    ''' Returns False if the wallet does not exist.
    ''' </summary>
    Public Shared Function UpdateWallet(walletId As Integer, name As String, newBalanceCentavos As Long) As Boolean
        ValidateName(name)
        If newBalanceCentavos < 0L Then
            Throw New ArgumentException("The balance cannot be negative.", NameOf(newBalanceCentavos))
        End If

        Dim wallet As Wallet = WalletRepository.GetById(walletId)
        If wallet Is Nothing Then
            Return False
        End If

        wallet.Name = name.Trim()
        wallet.BalanceCentavos = newBalanceCentavos
        Return WalletRepository.Update(wallet)
    End Function

    ''' <summary>
    ''' Deletes a wallet and, because of the ON DELETE CASCADE rule in schema.sql,
    ''' every transaction that belongs to it. Returns False if the wallet does not exist.
    ''' </summary>
    Public Shared Function DeleteWallet(walletId As Integer) As Boolean
        Return WalletRepository.Delete(walletId)
    End Function

    ' ------------------------------------------------------------------
    ' Helpers
    ' ------------------------------------------------------------------

    Private Shared Sub ValidateName(name As String)
        If String.IsNullOrWhiteSpace(name) Then
            Throw New ArgumentException("The wallet name cannot be empty.", NameOf(name))
        End If

        If name.Trim().Length > 100 Then
            Throw New ArgumentException("The wallet name cannot exceed 100 characters.", NameOf(name))
        End If
    End Sub

End Class
