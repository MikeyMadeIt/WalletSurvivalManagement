Module Program
    Sub Main(args As String())
        Try
            DatabaseInitializer.Initialize()
            WalletService.NormalizeWalletIds()
        Catch ex As Exception
            Console.WriteLine("Database error: " & ex.Message)
            Console.WriteLine("Press Enter to exit...")
            Console.ReadLine()
            Return
        End Try

        Console.WriteLine("Database ready at:")
        Console.WriteLine(DatabaseConnection.DatabasePath)

        MainController.Run()
    End Sub
End Module
