Option Strict On

Imports System
Imports System.Collections.Generic
Imports System.Globalization

''' <summary>
''' Shared console helpers for every controller.
''' Every Read* method loops until the input is valid, so bad input never crashes a menu.
''' Money is typed in pesos (150.75) and converted to integer centavos (15075).
''' </summary>
Public Module ConsoleHelper

    Private Const MaxPesos As Decimal = 1000000000D

    ' ------------------------------------------------------------------
    ' Output
    ' ------------------------------------------------------------------

    Public Sub PrintHeader(title As String)
        Console.WriteLine()
        Console.WriteLine("========================================")
        Console.WriteLine("  " & title)
        Console.WriteLine("========================================")
    End Sub

    Public Sub PrintInfo(message As String)
        Console.WriteLine(message)
    End Sub

    Public Sub PrintError(message As String)
        Console.WriteLine("[!] " & message)
    End Sub

    ''' <summary>Shows an exception message without the technical "(Parameter '...')" tail.</summary>
    Public Sub ShowError(ex As Exception)
        Dim message As String = ex.Message
        Dim cut As Integer = message.IndexOf(" (Parameter '", StringComparison.Ordinal)
        If cut > 0 Then
            message = message.Substring(0, cut)
        End If

        If TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException Then
            PrintError(message)
        Else
            PrintError("Something went wrong: " & message)
        End If
    End Sub

    Public Sub Pause()
        Console.WriteLine()
        Console.Write("Press Enter to continue...")
        Console.ReadLine()
    End Sub

    ''' <summary>150.75 pesos is stored as 15075 centavos. Shows it as "PHP 150.75".</summary>
    Public Function FormatMoney(centavos As Long) As String
        Dim pesos As Decimal = CDec(centavos) / 100D
        Return "PHP " & pesos.ToString("N2", CultureInfo.InvariantCulture)
    End Function

    Public Function FormatPercent(value As Decimal) As String
        Return value.ToString("N1", CultureInfo.InvariantCulture) & "%"
    End Function

    ''' <summary>Cuts or pads text to exactly this width (for table columns).</summary>
    Public Function Fit(text As String, width As Integer) As String
        Dim value As String = If(text, String.Empty)
        If value.Length > width Then
            Return value.Substring(0, width - 1) & "~"
        End If
        Return value.PadRight(width)
    End Function

    ' ------------------------------------------------------------------
    ' Input
    ' ------------------------------------------------------------------

    Private Function ReadLineOrExit() As String
        Dim raw As String = Console.ReadLine()
        If raw Is Nothing Then
            ' Input was closed (Ctrl+Z / Ctrl+D): stop instead of looping forever.
            Environment.Exit(0)
        End If
        Return If(raw, String.Empty).Trim()
    End Function

    ''' <summary>Reads a menu choice between minValue and maxValue (inclusive).</summary>
    Public Function ReadChoice(prompt As String, minValue As Integer, maxValue As Integer) As Integer
        Do
            Console.Write(prompt)
            Dim value As Integer
            If Integer.TryParse(ReadLineOrExit(), NumberStyles.None, CultureInfo.InvariantCulture, value) _
               AndAlso value >= minValue AndAlso value <= maxValue Then
                Return value
            End If
            PrintError("Invalid choice. Enter a number from " & minValue.ToString() & " to " & maxValue.ToString() & ".")
        Loop
    End Function

    ''' <summary>Reads a non-empty string.</summary>
    Public Function ReadText(prompt As String) As String
        Do
            Console.Write(prompt)
            Dim raw As String = ReadLineOrExit()
            If raw.Length > 0 Then
                Return raw
            End If
            PrintError("This cannot be empty.")
        Loop
    End Function

    ''' <summary>Reads a string that may be left empty (returns "" when the user just presses Enter).</summary>
    Public Function ReadOptionalText(prompt As String) As String
        Console.Write(prompt)
        Return ReadLineOrExit()
    End Function

    ''' <summary>Reads an ID: a whole number greater than 0.</summary>
    Public Function ReadId(prompt As String) As Integer
        Do
            Console.Write(prompt)
            Dim value As Integer
            If Integer.TryParse(ReadLineOrExit(), NumberStyles.None, CultureInfo.InvariantCulture, value) _
               AndAlso value > 0 Then
                Return value
            End If
            PrintError("Enter a valid ID (a whole number greater than 0).")
        Loop
    End Function

    Private Function TryParsePesos(raw As String, allowZero As Boolean,
                                   ByRef centavos As Long, ByRef message As String) As Boolean
        Dim pesos As Decimal
        If Not Decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, pesos) Then
            message = "Enter a valid amount, like 150 or 150.75."
            Return False
        End If

        If Decimal.Round(pesos, 2) <> pesos Then
            message = "Use at most 2 decimal places."
            Return False
        End If

        If pesos < 0D Then
            message = "The amount cannot be negative."
            Return False
        End If

        If pesos = 0D AndAlso Not allowZero Then
            message = "The amount must be greater than zero."
            Return False
        End If

        If pesos > MaxPesos Then
            message = "That amount is too large."
            Return False
        End If

        centavos = CLng(pesos * 100D)
        Return True
    End Function

    ''' <summary>Reads an amount in pesos and returns it in centavos. allowZero = True accepts 0.</summary>
    Public Function ReadPesos(prompt As String, allowZero As Boolean) As Long
        Do
            Console.Write(prompt)
            Dim centavos As Long
            Dim message As String = String.Empty
            If TryParsePesos(ReadLineOrExit(), allowZero, centavos, message) Then
                Return centavos
            End If
            PrintError(message)
        Loop
    End Function

    ''' <summary>
    ''' Like ReadPesos, but pressing Enter keeps the current value.
    ''' Returns True (and sets value) only when the user typed a new amount.
    ''' </summary>
    Public Function TryReadOptionalPesos(prompt As String, allowZero As Boolean, ByRef value As Long) As Boolean
        Do
            Console.Write(prompt)
            Dim raw As String = ReadLineOrExit()
            If raw.Length = 0 Then
                Return False
            End If

            Dim centavos As Long
            Dim message As String = String.Empty
            If TryParsePesos(raw, allowZero, centavos, message) Then
                value = centavos
                Return True
            End If
            PrintError(message)
        Loop
    End Function

    ''' <summary>Reads a date as yyyy-MM-dd.</summary>
    Public Function ReadDate(prompt As String) As DateTime
        Do
            Console.Write(prompt & " (yyyy-MM-dd): ")
            Dim value As DateTime
            If DateTime.TryParseExact(ReadLineOrExit(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, value) Then
                Return value
            End If
            PrintError("Invalid date. Use the format yyyy-MM-dd, for example 2026-12-03.")
        Loop
    End Function

    ''' <summary>Reads a date; pressing Enter means today.</summary>
    Public Function ReadDateOrToday(prompt As String) As DateTime
        Do
            Console.Write(prompt & " (yyyy-MM-dd) [Enter = today]: ")
            Dim raw As String = ReadLineOrExit()
            If raw.Length = 0 Then
                Return DateTime.Today
            End If

            Dim value As DateTime
            If DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, value) Then
                Return value
            End If
            PrintError("Invalid date. Use the format yyyy-MM-dd, for example 2026-12-03.")
        Loop
    End Function

    ''' <summary>Reads a date; pressing Enter keeps the current value (returns False).</summary>
    Public Function TryReadOptionalDate(prompt As String, ByRef value As DateTime) As Boolean
        Do
            Console.Write(prompt)
            Dim raw As String = ReadLineOrExit()
            If raw.Length = 0 Then
                Return False
            End If

            Dim parsed As DateTime
            If DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, parsed) Then
                value = parsed
                Return True
            End If
            PrintError("Invalid date. Use the format yyyy-MM-dd, for example 2026-12-03.")
        Loop
    End Function

    ''' <summary>Reads a start and end date; loops until the start is not after the end.</summary>
    Public Sub ReadDateRange(ByRef startDate As DateTime, ByRef endDate As DateTime)
        Do
            startDate = ReadDate("Start date")
            endDate = ReadDate("End date")
            If startDate.Date <= endDate.Date Then
                Return
            End If
            PrintError("The start date cannot be after the end date. Try again.")
        Loop
    End Sub

    ''' <summary>Reads a month 1 - 12; Enter = the current month.</summary>
    Public Function ReadMonth() As Integer
        Do
            Console.Write("Month (1-12) [Enter = current month]: ")
            Dim raw As String = ReadLineOrExit()
            If raw.Length = 0 Then
                Return DateTime.Today.Month
            End If

            Dim value As Integer
            If Integer.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, value) _
               AndAlso value >= 1 AndAlso value <= 12 Then
                Return value
            End If
            PrintError("Enter a month from 1 to 12.")
        Loop
    End Function

    ''' <summary>Reads a year 2000 - 2100; Enter = the current year.</summary>
    Public Function ReadYear() As Integer
        Do
            Console.Write("Year [Enter = current year]: ")
            Dim raw As String = ReadLineOrExit()
            If raw.Length = 0 Then
                Return DateTime.Today.Year
            End If

            Dim value As Integer
            If Integer.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, value) _
               AndAlso value >= 2000 AndAlso value <= 2100 Then
                Return value
            End If
            PrintError("Enter a year from 2000 to 2100.")
        Loop
    End Function

    ''' <summary>Asks a yes/no question.</summary>
    Public Function Confirm(prompt As String) As Boolean
        Do
            Console.Write(prompt & " (y/n): ")
            Dim raw As String = ReadLineOrExit().ToLowerInvariant()
            If raw = "y" OrElse raw = "yes" Then
                Return True
            End If
            If raw = "n" OrElse raw = "no" Then
                Return False
            End If
            PrintError("Please answer y or n.")
        Loop
    End Function

    ''' <summary>Asks Income or Expense and returns the matching Transaction.Type text.</summary>
    Public Function ReadTransactionType() As String
        Console.WriteLine("1. Income")
        Console.WriteLine("2. Expense")
        Dim choice As Integer = ReadChoice("Type: ", 1, 2)
        If choice = 1 Then
            Return Transaction.TypeIncome
        End If
        Return Transaction.TypeExpense
    End Function

    ' ------------------------------------------------------------------
    ' Pickers: list the choices, then make the user pick a valid ID
    ' ------------------------------------------------------------------

    ''' <summary>Lists the wallets and returns the chosen wallet ID, or 0 if there are no wallets.</summary>
    Public Function PickWalletId() As Integer
        Dim wallets As List(Of Wallet) = WalletService.GetAllWallets()
        If wallets.Count = 0 Then
            PrintError("There are no wallets yet. Create a wallet first.")
            Return 0
        End If

        Console.WriteLine()
        Console.WriteLine("Wallets:")
        Dim ids As New List(Of Integer)()
        For Each wallet As Wallet In wallets
            ids.Add(wallet.WalletId)
            Console.WriteLine("  " & wallet.WalletId.ToString().PadLeft(3) & ". " &
                              Fit(wallet.Name, 22) & FormatMoney(wallet.BalanceCentavos).PadLeft(18))
        Next

        Do
            Dim id As Integer = ReadId("Wallet ID: ")
            If ids.Contains(id) Then
                Return id
            End If
            PrintError("Choose one of the wallet IDs listed above.")
        Loop
    End Function

    ''' <summary>Lists the categories of one type (Income or Expense) and returns the chosen ID, or 0 if none.</summary>
    Public Function PickCategoryId(categoryType As String) As Integer
        Dim ids As New List(Of Integer)()

        Console.WriteLine()
        Console.WriteLine(categoryType & " categories:")
        For Each category As Category In CategoryRepository.GetByType(categoryType)
            ids.Add(category.CategoryId)
            Console.WriteLine("  " & category.CategoryId.ToString().PadLeft(3) & ". " & category.Name)
        Next

        If ids.Count = 0 Then
            PrintError("There are no " & categoryType.ToLowerInvariant() & " categories.")
            Return 0
        End If

        Do
            Dim id As Integer = ReadId("Category ID: ")
            If ids.Contains(id) Then
                Return id
            End If
            PrintError("Choose one of the category IDs listed above.")
        Loop
    End Function

    ''' <summary>Maps category ID to category name (income and expense categories).</summary>
    Public Function GetCategoryNames() As Dictionary(Of Integer, String)
        Dim names As New Dictionary(Of Integer, String)()
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeIncome)
            names(category.CategoryId) = category.Name
        Next
        For Each category As Category In CategoryRepository.GetByType(Transaction.TypeExpense)
            names(category.CategoryId) = category.Name
        Next
        Return names
    End Function

    Public Function LookupName(names As Dictionary(Of Integer, String), id As Integer, prefix As String) As String
        Dim value As String = Nothing
        If names.TryGetValue(id, value) Then
            Return value
        End If
        Return prefix & " #" & id.ToString()
    End Function

    ' ------------------------------------------------------------------
    ' Shared tables
    ' ------------------------------------------------------------------

    Public Sub PrintTransactions(transactions As List(Of Transaction))
        If transactions Is Nothing OrElse transactions.Count = 0 Then
            PrintInfo("No transactions found.")
            Return
        End If

        Dim categoryNames As Dictionary(Of Integer, String) = GetCategoryNames()
        Dim walletNames As New Dictionary(Of Integer, String)()
        For Each wallet As Wallet In WalletService.GetAllWallets()
            walletNames(wallet.WalletId) = wallet.Name
        Next

        Console.WriteLine()
        Console.WriteLine(Fit("ID", 6) & Fit("Date", 12) & Fit("Type", 9) & Fit("Wallet", 16) &
                          Fit("Category", 16) & "Amount".PadLeft(18) & "  Description")
        Console.WriteLine(New String("-"c, 100))

        For Each entry As Transaction In transactions
            Dim sign As String = If(entry.Type = Transaction.TypeIncome, "+", "-")
            Console.WriteLine(Fit(entry.TransactionId.ToString(), 6) &
                              Fit(entry.TransactionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), 12) &
                              Fit(entry.Type, 9) &
                              Fit(LookupName(walletNames, entry.WalletId, "Wallet"), 16) &
                              Fit(LookupName(categoryNames, entry.CategoryId, "Category"), 16) &
                              (sign & FormatMoney(entry.AmountCentavos)).PadLeft(18) &
                              "  " & entry.Description)
        Next

        Console.WriteLine(New String("-"c, 100))
        Console.WriteLine(transactions.Count.ToString() & " transaction(s).")
    End Sub

    Public Sub PrintBudgetStatuses(statuses As List(Of BudgetStatus), categoryNames As Dictionary(Of Integer, String))
        Console.WriteLine()
        Console.WriteLine(Fit("Category", 18) & "Limit".PadLeft(16) & "Spent".PadLeft(16) &
                          "Remaining".PadLeft(17) & "Used".PadLeft(9) & "  Status")
        Console.WriteLine(New String("-"c, 92))

        For Each status As BudgetStatus In statuses
            Dim label As String = "OK"
            If status.IsOverBudget Then
                label = "OVER BUDGET"
            ElseIf status.IsNearLimit Then
                label = "NEAR LIMIT"
            End If

            Console.WriteLine(Fit(LookupName(categoryNames, status.Budget.CategoryId, "Category"), 18) &
                              FormatMoney(status.Budget.LimitCentavos).PadLeft(16) &
                              FormatMoney(status.SpentCentavos).PadLeft(16) &
                              FormatMoney(status.RemainingCentavos).PadLeft(17) &
                              FormatPercent(status.PercentUsed).PadLeft(9) &
                              "  " & label)
        Next
        Console.WriteLine(New String("-"c, 92))
    End Sub

End Module
