Option Strict On

''' <summary>Console presentation for the application menu.</summary>
Public NotInheritable Class MainMenuView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("WALLET SURVIVAL MANAGEMENT", "Wallets", "Transactions", "Budgets",
                                "Savings Goals", "Reports", "Manage Categories", "Exit")
    End Sub

    Public Shared Sub DisplayGoodbye()
        ConsoleHelper.PrintInfo("Goodbye!")
    End Sub
End Class
