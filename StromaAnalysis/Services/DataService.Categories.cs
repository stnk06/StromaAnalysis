using Microsoft.Data.SqlClient;
using StromaAnalysis.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        #region ProductCategories CRUD

        public static List<ProductCategory> GetCategories()
        {
            var categories = new List<ProductCategory>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return categories;

            string query = "SELECT CategoryID, CategoryName, Description FROM dbo.ProductCategories ORDER BY CategoryName;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        connection.Open();
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                categories.Add(new ProductCategory
                                {
                                    CategoryID = (int)reader["CategoryID"],
                                    CategoryName = (string)reader["CategoryName"],
                                    Description = SafeGetString(reader, "Description")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения категорий: {ex.Message}");
            }

            return categories;
        }

        public static bool AddCategory(ProductCategory category)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "INSERT INTO dbo.ProductCategories (CategoryName, Description) VALUES (@CategoryName, @Description);";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryName", category.CategoryName);
                        command.Parameters.AddWithValue("@Description", (object)category.Description ?? DBNull.Value);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка добавления категории: {ex.Message}");
                return false;
            }
        }

        public static bool UpdateCategory(ProductCategory category)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                UPDATE dbo.ProductCategories
                SET CategoryName = @CategoryName,
                    Description = @Description
                WHERE CategoryID = @CategoryID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryName", category.CategoryName);
                        command.Parameters.AddWithValue("@Description", (object)category.Description ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CategoryID", category.CategoryID);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка обновления категории (ID: {category.CategoryID}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteCategory(int categoryId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.ProductCategories WHERE CategoryID = @CategoryID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryID", categoryId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ShowError("Ошибка удаления: Эта категория используется в таблице 'Продукция'.\n\nСначала удалите или измените связанные продукты.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления категории (ID: {categoryId}): {ex.Message}");
                return false;
            }
        }

        #endregion
    }
}