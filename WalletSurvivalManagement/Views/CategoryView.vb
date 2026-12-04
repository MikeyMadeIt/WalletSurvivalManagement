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

        Dim rows As New List(Of String())()
        For index As Integer = 0 To categories.Count - 1
            Dim category As Category = categories(index)
            rows.Add(New String() {(index + 1).ToString(), category.CategoryId.ToString(), category.Type, category.Name})
        Next
        ConsoleHelper.PrintTable(New String() {"No.", "ID", "Type", "Category"}, rows,
                                 New Integer() {6, 8, 14, 38}, New Integer() {1})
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
