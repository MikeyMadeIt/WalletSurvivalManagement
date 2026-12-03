Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Console menus and display for category management.</summary>
Public NotInheritable Class CategoryView
    Private Sub New()
    End Sub

    Public Shared Sub DisplayMenu()
        ConsoleHelper.PrintMenu("CATEGORY MANAGEMENT", "View categories", "Add category", "Delete category", "Back")
    End Sub

    Public Shared Sub DisplayCategories(categories As IList(Of Category))
        ConsoleHelper.PrintHeader("CATEGORIES")
        If categories Is Nothing OrElse categories.Count = 0 Then
            ConsoleHelper.PrintInfo("No categories found.")
            Return
        End If

        Console.WriteLine()
        Console.WriteLine(ConsoleHelper.Fit("No.", 6) & ConsoleHelper.Fit("ID", 8) &
                          ConsoleHelper.Fit("Type", 14) & "Name")
        Console.WriteLine(New String("-"c, 60))
        For index As Integer = 0 To categories.Count - 1
            Dim category As Category = categories(index)
            Console.WriteLine(ConsoleHelper.Fit((index + 1).ToString(), 6) &
                              ConsoleHelper.Fit(category.CategoryId.ToString(), 8) &
                              ConsoleHelper.Fit(category.Type, 14) & category.Name)
        Next
    End Sub

    Public Shared Function ReadNewCategory() As Category
        ConsoleHelper.PrintHeader("ADD CATEGORY")
        ConsoleHelper.PrintMenu("CATEGORY TYPE", "Income", "Expense")
        Dim categoryType As String = If(ConsoleHelper.ReadChoice("Choose a type: ", 1, 2) = 1,
                                        Transaction.TypeIncome, Transaction.TypeExpense)
        Dim name As String = ConsoleHelper.ReadText("Category name: ", CategoryService.MaxCategoryNameLength)
        Return New Category With {.Name = name, .Type = categoryType}
    End Function

    Public Shared Function ReadCategoryId() As Integer
        Return ConsoleHelper.ReadId("Category ID: ")
    End Function

    Public Shared Function ConfirmDelete(category As Category) As Boolean
        Return ConsoleHelper.Confirm("Delete '" & category.Name & "'? Any budgets for it will also be deleted.")
    End Function
End Class
