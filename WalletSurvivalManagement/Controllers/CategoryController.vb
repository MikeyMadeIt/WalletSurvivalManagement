Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Routes category management actions between its view and service.</summary>
Public NotInheritable Class CategoryController
    Private Sub New()
    End Sub

    Public Shared Sub Run()
        Do
            CategoryView.DisplayMenu()
            Dim choice As Integer = ConsoleHelper.ReadChoice("Choose an option: ", 1, 4)
            Try
                Select Case choice
                    Case 1 : CategoryView.DisplayCategories(CategoryService.GetAllCategories())
                    Case 2 : AddCategory()
                    Case 3 : DeleteCategory()
                    Case 4 : Return
                End Select
            Catch ex As Exception
                ConsoleHelper.ShowError(ex)
            End Try
        Loop
    End Sub

    Private Shared Sub AddCategory()
        Dim input As Category = CategoryView.ReadNewCategory()
        Dim newId As Integer = CategoryService.AddCategory(input.Name, input.Type)
        ConsoleHelper.PrintSuccess("Category added (ID " & newId.ToString() & ").")
    End Sub

    Private Shared Sub DeleteCategory()
        Dim categories As List(Of Category) = CategoryService.GetAllCategories()
        CategoryView.DisplayCategories(categories)
        If categories.Count = 0 Then Return

        Dim categoryId As Integer = CategoryView.ReadCategoryId()
        Dim selected As Category = categories.Find(Function(item) item.CategoryId = categoryId)
        If selected Is Nothing Then
            ConsoleHelper.PrintError("No category with that ID was found.")
            Return
        End If
        If Not CategoryView.ConfirmDelete(selected) Then
            ConsoleHelper.PrintInfo("Cancelled.")
            Return
        End If

        If CategoryService.DeleteCategory(categoryId) Then
            ConsoleHelper.PrintSuccess("Category deleted.")
        Else
            ConsoleHelper.PrintError("The category no longer exists.")
        End If
    End Sub
End Class
