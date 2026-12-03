Imports System
Imports System.IO
Imports Microsoft.Data.Sqlite

Module Program
    Sub Main(args As String())
        Try
            RunTests(args)
        Catch ex As Exception
            Console.Error.WriteLine(ex.ToString())
            Environment.ExitCode = 1
        End Try
    End Sub

    Private Sub RunTests(args As String())
        ' Keep all destructive test database operations isolated from user application data.
        Environment.SetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR",
                                          Path.Combine(AppContext.BaseDirectory, "TestDatabase"))

        If args.Length > 0 AndAlso args(0) = "verify-persistence" Then
            Assert(WalletService.GetWalletById(1) IsNot Nothing, "wallet is available after restart")
            Assert(WalletService.GetWalletById(1).BalanceCentavos = 50000L, "wallet balance persisted")
            Assert(SavingsService.GetProgress(1).Goal.SavedCentavos = 20000L, "savings total persisted")
            Console.WriteLine("PASS: persistence after a separate process restart")
            Return
        End If

        ' This test project has its own output directory and database. Remove only its
        ' prior test database so each full run starts from a known isolated state.
        DeleteIfPresent(DatabaseConnection.DatabasePath)
        DeleteIfPresent(DatabaseConnection.DatabasePath & "-wal")
        DeleteIfPresent(DatabaseConnection.DatabasePath & "-shm")
        DatabaseInitializer.Initialize()

        Assert(WalletRepository.GetAll().Count = 0, "fresh database has no wallets")
        Assert(CategoryRepository.GetAll().Count >= 10, "default categories are initialized")
        Dim categoriesBeforeAdd As Integer = CategoryService.GetAllCategories().Count
        Dim temporaryCategoryId As Integer = CategoryService.AddCategory("Audit Misc", Transaction.TypeExpense)
        Assert(CategoryService.GetAllCategories().Count = categoriesBeforeAdd + 1, "category add and list")
        ExpectInvalidOperation(Sub() CategoryService.AddCategory(" audit misc ", Transaction.TypeExpense),
                               "category duplicates are rejected without case sensitivity")
        Assert(CategoryService.DeleteCategory(temporaryCategoryId), "unused category can be deleted")
        Assert(TransactionService.GetAllTransactions().Count = 0, "fresh database has no transactions")
        Assert(SavingsService.GetAllGoals().Count = 0, "fresh database has no savings goals")

        Dim walletId As Integer = WalletService.CreateWallet("Audit wallet", 100000L)
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 100000L, "wallet create and read")
        Assert(WalletService.UpdateWallet(walletId, "Updated audit wallet", 100000L), "wallet update")
        Assert(WalletService.GetWalletById(walletId).Name = "Updated audit wallet", "wallet update persisted")

        Dim salary As Category = CategoryRepository.GetByType(Transaction.TypeIncome).Find(Function(item) item.Name = "Salary")
        Dim food As Category = CategoryRepository.GetByType(Transaction.TypeExpense).Find(Function(item) item.Name = "Food")
        Dim savingsCategory As Category = CategoryRepository.GetByType(Transaction.TypeExpense).Find(Function(item) item.Name = "Savings")
        Dim incomeId As Integer = TransactionService.RecordIncome(walletId, salary.CategoryId, 50000L, "test income", Date.Today)
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 150000L, "income adds to wallet balance")
        Dim expenseId As Integer = TransactionService.RecordExpense(walletId, food.CategoryId, 25000L, "test food", Date.Today)
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 125000L, "expense subtracts from wallet balance")
        Assert(TransactionService.GetTransactionById(incomeId) IsNot Nothing, "transaction read by ID")
        Dim temporaryUsedCategoryId As Integer = CategoryService.AddCategory("Audit Used", Transaction.TypeExpense)
        Dim temporaryUsedTransactionId As Integer = TransactionService.RecordExpense(
            walletId, temporaryUsedCategoryId, 100L, "category use", Date.Today)
        ExpectInvalidOperation(Sub() CategoryService.DeleteCategory(temporaryUsedCategoryId),
                               "category in use by a transaction cannot be deleted")
        Assert(TransactionService.DeleteTransaction(temporaryUsedTransactionId), "category-use test transaction is deleted")
        Assert(CategoryService.DeleteCategory(temporaryUsedCategoryId), "category can be deleted after its transaction is removed")

        ExpectInvalidOperation(
            Sub() TransactionService.RecordExpense(walletId, food.CategoryId, 200000L, "too much", Date.Today),
            "insufficient funds are rejected")
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 125000L, "rejected expense leaves balance intact")

        Dim expense As Transaction = TransactionService.GetTransactionById(expenseId)
        expense.AmountCentavos = 30000L
        Assert(TransactionService.UpdateTransaction(expense), "transaction update")
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 120000L, "updated expense adjusts balance")
        Assert(TransactionService.SearchByTransactionId(TransactionService.GetAllTransactions(), incomeId) IsNot Nothing,
               "linear search finds existing ID")
        Assert(TransactionService.SearchByTransactionId(TransactionService.GetAllTransactions(), 999999) Is Nothing,
               "linear search handles missing ID")
        Assert(TransactionService.SortByAmount(TransactionService.GetAllTransactions(), True)(0).AmountCentavos = 30000L,
               "ascending amount sort")
        Assert(TransactionService.SortByAmount(TransactionService.GetAllTransactions(), False)(0).AmountCentavos = 50000L,
               "descending amount sort")
        Assert(TransactionService.GroupExpensesByCategory(TransactionService.GetAllTransactions())(food.CategoryId) = 30000L,
               "expense grouping")

        Dim budgetId As Integer = BudgetService.SetBudget(food.CategoryId, 25000L, Date.Today.Month, Date.Today.Year)
        ExpectArgumentException(Sub() BudgetService.GetBudgetsForMonth(13, Date.Today.Year),
                                "invalid month is rejected")
        ExpectArgumentException(Sub() BudgetService.GetBudgetsForMonth(Date.Today.Month, 10000),
                                "invalid year is rejected")
        Assert(BudgetService.GetBudgetsForMonth(Date.Today.Month, Date.Today.Year).Exists(
                   Function(item) item.BudgetId = budgetId), "monthly budget filter includes selected period")
        Dim anotherMonth As Integer = If(Date.Today.Month = 12, 1, Date.Today.Month + 1)
        Dim anotherYear As Integer = If(Date.Today.Month = 12, Date.Today.Year + 1, Date.Today.Year)
        Dim otherBudgetId As Integer = BudgetService.SetBudget(food.CategoryId, 99999L, anotherMonth, anotherYear)
        Assert(Not BudgetService.GetBudgetsForMonth(Date.Today.Month, Date.Today.Year).Exists(
                   Function(item) item.BudgetId = otherBudgetId), "monthly budget filter excludes other periods")
        Assert(BudgetService.DeleteBudget(otherBudgetId), "other-period test budget is deleted")
        Dim status As BudgetStatus = BudgetService.GetBudgetStatus(budgetId)
        Assert(status.SpentCentavos = 30000L AndAlso status.RemainingCentavos = -5000L AndAlso
               status.PercentUsed = 120D AndAlso status.IsOverBudget, "overspent budget math")
        Assert(BudgetService.UpdateBudgetLimit(budgetId, 30000L), "budget update")
        Assert(BudgetService.GetBudgetStatus(budgetId).RemainingCentavos = 0L, "fully used budget math")
        Dim budgetReport As BudgetReport = ReportService.GetBudgetReport(Date.Today.Month, Date.Today.Year)
        Assert(budgetReport.TotalLimitCentavos = 30000L AndAlso budgetReport.TotalSpentCentavos = 30000L,
               "budget report totals")
        Assert(BudgetService.DeleteBudget(budgetId), "budget delete")

        Dim goalId As Integer = SavingsService.CreateGoal("Emergency fund", 50000L)
        Assert(SavingsService.GetAllGoals().Exists(Function(item) item.GoalId = goalId),
               "service returns all savings goals for the screen")
        Dim progress As SavingsProgress = SavingsService.Contribute(goalId, walletId, 20000L)
        Assert(progress.Goal.SavedCentavos = 20000L AndAlso progress.RemainingCentavos = 30000L AndAlso
               progress.PercentSaved = 40D, "savings contribution and progress")
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 100000L, "savings contribution debits wallet")
        Dim savingsEntry As Transaction = TransactionService.GetTransactionsByCategory(savingsCategory.CategoryId)(0)
        ExpectInvalidOperation(Sub() TransactionService.DeleteTransaction(savingsEntry.TransactionId),
                               "savings expense cannot be deleted independently")
        ExpectInvalidOperation(Sub() TransactionService.UpdateTransaction(savingsEntry),
                               "savings expense cannot be updated independently")
        Dim savedBeforeFailedContribution As Long = SavingsService.GetProgress(goalId).Goal.SavedCentavos
        Dim transactionsBeforeFailedContribution As Integer = TransactionService.GetAllTransactions().Count
        Dim invalidWalletExpense As New Transaction With {
            .WalletId = 999999,
            .CategoryId = savingsCategory.CategoryId,
            .Type = Transaction.TypeExpense,
            .AmountCentavos = 100L,
            .Description = "atomic rollback probe",
            .TransactionDate = Date.Today
        }
        Dim failedContribution As Boolean = False
        Try
            SavingsRepository.AddContribution(goalId, 100L, invalidWalletExpense)
        Catch ex As Exception
            failedContribution = True
        End Try
        Assert(failedContribution, "invalid contribution transaction is rejected")
        Assert(SavingsService.GetProgress(goalId).Goal.SavedCentavos = savedBeforeFailedContribution AndAlso
               TransactionService.GetAllTransactions().Count = transactionsBeforeFailedContribution,
               "failed savings contribution rolls back all related data")
        Assert(ReportService.GetExpenseReport().GrandTotalCentavos = 50000L, "expense report grand total")

        Dim survivalDays As Decimal? = WalletService.GetSurvivalEstimateDays(walletId, Date.Today, Date.Today)
        Assert(survivalDays.HasValue AndAlso Decimal.Round(survivalDays.Value, 2) = 2D,
               "survival estimate uses today's expenses")
        Assert(Not TransactionService.DeleteTransaction(999999), "deleting missing transaction returns false")
        Assert(TransactionService.DeleteTransaction(incomeId), "transaction delete")
        Assert(WalletService.GetWalletById(walletId).BalanceCentavos = 50000L, "deleting income reverses wallet effect")

        Dim secondaryWalletId As Integer = WalletService.CreateWallet("Temporary wallet", 0L)
        Dim secondaryIncomeId As Integer = TransactionService.RecordIncome(secondaryWalletId, salary.CategoryId, 100L, "temporary", Date.Today)
        Dim secondaryExpenseId As Integer = TransactionService.RecordExpense(secondaryWalletId, food.CategoryId, 100L, "temporary", Date.Today)
        ExpectInvalidOperation(Sub() TransactionService.DeleteTransaction(secondaryIncomeId),
                               "income deletion cannot make a wallet negative")
        Assert(WalletService.GetWalletById(secondaryWalletId).BalanceCentavos = 0L,
               "rejected income deletion preserves wallet balance")
        Assert(TransactionService.DeleteTransaction(secondaryExpenseId), "secondary expense delete")
        Assert(TransactionService.DeleteTransaction(secondaryIncomeId), "secondary income delete after reversal")
        Dim secondaryGoalId As Integer = SavingsService.CreateGoal("Short goal", 1000L)
        Assert(SavingsService.UpdateGoal(secondaryGoalId, "Updated goal", 2000L), "savings goal update")
        Assert(SavingsService.DeleteGoal(secondaryGoalId), "savings goal delete")
        Assert(WalletService.DeleteWallet(secondaryWalletId), "wallet delete")
        Assert(WalletService.GetWalletById(secondaryWalletId) Is Nothing, "deleted wallet is absent")

        ExpectArgumentException(Sub() WalletService.CreateWallet(New String("x"c, 101), 0L),
                                 "wallet names are length limited")
        ExpectArgumentException(
            Sub() TransactionService.RecordIncome(walletId, salary.CategoryId, 1L, "future", Date.Today.AddDays(1)),
            "future transaction dates are rejected")

        TestWalletIdResequence()

        Console.WriteLine("PASS: initialization, wallet CRUD, transaction CRUD, insufficient funds, search, sorting, grouping, budgets, savings, reports, survival, and service validation")
    End Sub

    Private Sub TestWalletIdResequence()
        Dim previousDatabaseDirectory As String = Environment.GetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR")
        Dim testDirectory As String = Path.Combine(AppContext.BaseDirectory, "WalletIdSequenceTestDatabase")
        Environment.SetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR", testDirectory)

        Try
            DeleteIfPresent(DatabaseConnection.DatabasePath)
            DeleteIfPresent(DatabaseConnection.DatabasePath & "-wal")
            DeleteIfPresent(DatabaseConnection.DatabasePath & "-shm")
            Dim backupDirectory As String = Path.Combine(testDirectory, "Backups")
            If Directory.Exists(backupDirectory) Then Directory.Delete(backupDirectory, True)
            DatabaseInitializer.Initialize()

            Dim firstId As Integer = WalletService.CreateWallet("First", 0L)
            Dim secondId As Integer = WalletService.CreateWallet("Second", 0L)
            Dim thirdId As Integer = WalletService.CreateWallet("Third", 0L)
            Dim fourthId As Integer = WalletService.CreateWallet("Fourth", 0L)
            Assert(firstId = 1 AndAlso secondId = 2 AndAlso thirdId = 3 AndAlso fourthId = 4,
                   "new wallet IDs start at 1 and increase sequentially")

            Dim salary As Category = CategoryRepository.GetByType(Transaction.TypeIncome).Find(
                Function(item) item.Name = "Salary")
            Dim linkedTransactionId As Integer = TransactionService.RecordIncome(
                thirdId, salary.CategoryId, 100L, "wallet resequence relationship", Date.Today)

            Assert(WalletService.DeleteWallet(firstId), "delete first wallet before resequencing")
            Dim remaining As List(Of Wallet) = WalletService.GetAllWallets()
            Assert(remaining.Count = 3 AndAlso remaining(0).WalletId = 1 AndAlso remaining(0).Name = "Second" AndAlso
                   remaining(1).WalletId = 2 AndAlso remaining(1).Name = "Third" AndAlso
                   remaining(2).WalletId = 3 AndAlso remaining(2).Name = "Fourth",
                   "remaining wallets are resequenced in ascending order after first deletion")
            Dim linked As Transaction = TransactionService.GetTransactionById(linkedTransactionId)
            Assert(linked IsNot Nothing AndAlso linked.WalletId = 2 AndAlso
                   WalletService.GetWalletById(linked.WalletId).Name = "Third",
                   "wallet transaction reference follows its wallet during resequencing")
            Assert(WalletService.UpdateWallet(2, "Third updated", 100L),
                   "wallet update accepts the resequenced ID")
            Assert(TransactionService.SearchByTransactionId(TransactionService.GetAllTransactions(), linkedTransactionId).WalletId = 2,
                   "transaction search retains the correct wallet reference after resequencing")

            Assert(WalletService.DeleteWallet(2), "delete a middle wallet")
            remaining = WalletService.GetAllWallets()
            Assert(remaining.Count = 2 AndAlso remaining(0).WalletId = 1 AndAlso remaining(1).WalletId = 2,
                   "wallet IDs stay contiguous after middle deletion")
            Assert(WalletService.DeleteWallet(1), "delete wallets until one remains")
            remaining = WalletService.GetAllWallets()
            Assert(remaining.Count = 1 AndAlso remaining(0).WalletId = 1 AndAlso remaining(0).Name = "Fourth",
                   "the last remaining wallet is reset to ID 1")
            Assert(WalletService.CreateWallet("Next", 0L) = 2,
                   "next wallet after resequencing gets the next available ID")
            Assert(WalletService.DeleteWallet(1) AndAlso WalletService.DeleteWallet(1),
                   "delete all wallets after resequencing")
            Assert(WalletService.GetAllWallets().Count = 0 AndAlso
                   WalletService.CreateWallet("Restart at one", 0L) = 1,
                   "wallet ID sequence resets to 1 when all wallets are deleted")

            Dim legacySecondId As Integer = WalletService.CreateWallet("Legacy second", 0L)
            Dim legacyThirdId As Integer = WalletService.CreateWallet("Legacy third", 0L)
            Dim legacyTransactionId As Integer = TransactionService.RecordIncome(
                legacyThirdId, salary.CategoryId, 100L, "legacy wallet link", Date.Today)
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText = "DELETE FROM Wallets WHERE WalletId = 1"
                    command.ExecuteNonQuery()
                End Using
            End Using
            WalletService.NormalizeWalletIds()
            remaining = WalletService.GetAllWallets()
            Dim legacyTransaction As Transaction = TransactionService.GetTransactionById(legacyTransactionId)
            Assert(legacySecondId = 2 AndAlso legacyThirdId = 3 AndAlso remaining.Count = 2 AndAlso
                   remaining(0).WalletId = 1 AndAlso remaining(1).WalletId = 2 AndAlso
                   legacyTransaction.WalletId = 2 AndAlso
                   WalletService.GetWalletById(legacyTransaction.WalletId).Name = "Legacy third",
                   "startup normalization repairs legacy wallet gaps and preserves transaction references")
            Assert(WalletService.CreateWallet("After legacy repair", 0L) = 3,
                   "next generated ID follows a repaired legacy wallet sequence")

            DatabaseInitializer.Initialize()
            Assert(WalletService.GetAllWallets().Count = 3 AndAlso WalletService.GetAllWallets()(0).WalletId = 1 AndAlso
                   WalletService.GetAllWallets()(1).WalletId = 2 AndAlso WalletService.GetAllWallets()(2).WalletId = 3,
                   "wallet IDs remain correct after database reinitialization")
            Using connection As SqliteConnection = DatabaseConnection.GetConnection()
                Using command As SqliteCommand = connection.CreateCommand()
                    command.CommandText = "PRAGMA foreign_key_check"
                    Using reader As SqliteDataReader = command.ExecuteReader()
                        Assert(Not reader.Read(), "wallet resequencing leaves no broken foreign keys")
                    End Using
                End Using
            End Using
            Assert(Directory.Exists(backupDirectory) AndAlso Directory.GetFiles(backupDirectory, "*.db").Length >= 1,
                   "database backup is created before wallet ID changes")
        Finally
            Environment.SetEnvironmentVariable("WALLET_SURVIVAL_DB_DIR", previousDatabaseDirectory)
        End Try
    End Sub

    Private Sub DeleteIfPresent(path As String)
        If File.Exists(path) Then File.Delete(path)
    End Sub

    Private Sub Assert(condition As Boolean, description As String)
        If Not condition Then Throw New InvalidOperationException("FAIL: " & description)
    End Sub

    Private Sub ExpectInvalidOperation(action As Action, description As String)
        Try
            action()
        Catch ex As InvalidOperationException
            Console.WriteLine("PASS: " & description)
            Return
        End Try
        Throw New InvalidOperationException("FAIL: " & description)
    End Sub

    Private Sub ExpectArgumentException(action As Action, description As String)
        Try
            action()
        Catch ex As ArgumentException
            Console.WriteLine("PASS: " & description)
            Return
        End Try
        Throw New InvalidOperationException("FAIL: " & description)
    End Sub
End Module
