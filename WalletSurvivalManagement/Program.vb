Module Program
    Sub Main(args As String())
        Try
            DatabaseInitializer.Initialize()
            WalletService.NormalizeWalletIds()
        Catch ex As Exception
            ConsoleHelper.PrintError("Database initialization failed: " & ex.Message)
            ConsoleHelper.PrintInfo("Press Enter to exit.")
            Console.ReadLine()
            Return
        End Try

        ConsoleHelper.PrintInfo("Database ready.")
        ConsoleHelper.PrintWrapped("Path: " & DatabaseConnection.DatabasePath, "  ")

        MainController.Run()
    End Sub
End Module
