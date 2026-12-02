Module Program
    Sub Main(args As String())
        Try
            DatabaseInitializer.Initialize()
            Console.WriteLine("Database ready at:")
            Console.WriteLine(DatabaseConnection.DatabasePath)
        Catch ex As Exception
            Console.WriteLine("Database error: " & ex.Message)
        End Try

        Console.ReadLine()
    End Sub
End Module