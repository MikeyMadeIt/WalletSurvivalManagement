Option Strict On

Imports System
Imports System.Collections.Generic

''' <summary>Category rules and coordination with category and transaction repositories.</summary>
Public NotInheritable Class CategoryService
    Public Const MaxCategoryNameLength As Integer = 100

    Private Sub New()
    End Sub

    Public Shared Function GetAllCategories() As List(Of Category)
        Return CategoryRepository.GetAll()
    End Function

    Public Shared Function AddCategory(name As String, categoryType As String) As Integer
        If String.IsNullOrWhiteSpace(name) Then
            Throw New ArgumentException("The category name cannot be empty.", NameOf(name))
        End If

        Dim cleanName As String = name.Trim()
        If cleanName.Length > MaxCategoryNameLength Then
            Throw New ArgumentException("The category name cannot exceed 100 characters.", NameOf(name))
        End If
        If categoryType <> Transaction.TypeIncome AndAlso categoryType <> Transaction.TypeExpense Then
            Throw New ArgumentException("Choose Income or Expense for the category type.", NameOf(categoryType))
        End If

        For Each existing As Category In CategoryRepository.GetByType(categoryType)
            If String.Equals(existing.Name, cleanName, StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException("A category with that name already exists for this type.")
            End If
        Next

        Return CategoryRepository.Add(New Category With {.Name = cleanName, .Type = categoryType})
    End Function

    ''' <summary>Deletes an unused category. Categories assigned to transactions are retained.</summary>
    Public Shared Function DeleteCategory(categoryId As Integer) As Boolean
        If categoryId <= 0 Then
            Throw New ArgumentException("Choose a valid category ID.", NameOf(categoryId))
        End If

        Dim category As Category = CategoryRepository.GetById(categoryId)
        If category Is Nothing Then Return False

        If TransactionRepository.GetByCategory(categoryId).Count > 0 Then
            Throw New InvalidOperationException(
                "This category is assigned to existing transactions and cannot be deleted.")
        End If

        ' CategoryRepository.Delete also removes budgets linked to the category (schema cascade).
        Return CategoryRepository.Delete(categoryId)
    End Function
End Class
