using Microsoft.Data.SqlClient;
using StromaAnalysis.Models;
using StromaAnalysis.ViewModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        #region Products CRUD

        public static List<Product> GetProductsList()
        {
            var products = new List<Product>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return products;

            string query = "SELECT ProductID, ProductName, CostPrice, ListPrice, CategoryID, SKU FROM dbo.Products ORDER BY ProductName;";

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
                                products.Add(new Product
                                {
                                    ProductID = (int)reader["ProductID"],
                                    ProductName = (string)reader["ProductName"],
                                    CostPrice = (decimal)reader["CostPrice"],
                                    ListPrice = (decimal)reader["ListPrice"],
                                    CategoryID = SafeGet<int?>(reader, "CategoryID"),
                                    SKU = SafeGetString(reader, "SKU")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения списка продуктов: {ex.Message}");
            }
            return products;
        }

        public static List<ProductDisplay> GetProductsDisplay()
        {
            var products = new List<ProductDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return products;

            string query = @"
                SELECT 
                    p.ProductID, p.ProductName, p.SKU, p.CostPrice, p.ListPrice, p.CategoryID,
                    c.CategoryName
                FROM dbo.Products p
                LEFT JOIN dbo.ProductCategories c ON p.CategoryID = c.CategoryID
                ORDER BY p.ProductName;";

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
                                products.Add(new ProductDisplay
                                {
                                    ProductID = (int)reader["ProductID"],
                                    ProductName = (string)reader["ProductName"],
                                    SKU = SafeGetString(reader, "SKU"),
                                    CostPrice = (decimal)reader["CostPrice"],
                                    ListPrice = (decimal)reader["ListPrice"],
                                    CategoryID = SafeGet<int?>(reader, "CategoryID"),
                                    CategoryName = SafeGetString(reader, "CategoryName")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения продуктов для отображения: {ex.Message}");
            }

            return products;
        }

        public static bool AddProduct(Product product)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                INSERT INTO dbo.Products (ProductName, SKU, CategoryID, CostPrice, ListPrice) 
                VALUES (@ProductName, @SKU, @CategoryID, @CostPrice, @ListPrice);";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductName", product.ProductName);
                        command.Parameters.AddWithValue("@SKU", (object)product.SKU ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CategoryID", (object)product.CategoryID ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CostPrice", product.CostPrice);
                        command.Parameters.AddWithValue("@ListPrice", product.ListPrice);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка добавления продукта: {ex.Message}");
                return false;
            }
        }

        public static bool UpdateProduct(Product product)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                UPDATE dbo.Products
                SET ProductName = @ProductName,
                    SKU = @SKU,
                    CategoryID = @CategoryID,
                    CostPrice = @CostPrice,
                    ListPrice = @ListPrice
                WHERE ProductID = @ProductID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductName", product.ProductName);
                        command.Parameters.AddWithValue("@SKU", (object)product.SKU ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CategoryID", (object)product.CategoryID ?? DBNull.Value);
                        command.Parameters.AddWithValue("@CostPrice", product.CostPrice);
                        command.Parameters.AddWithValue("@ListPrice", product.ListPrice);
                        command.Parameters.AddWithValue("@ProductID", product.ProductID);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка обновления продукта (ID: {product.ProductID}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteProduct(int productId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.Products WHERE ProductID = @ProductID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductID", productId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ShowError("Ошибка удаления: Этот продукт используется в 'Продажах' или 'Производстве'.\n\nСначала удалите или измените связанные записи.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления продукта (ID: {productId}): {ex.Message}");
                return false;
            }
        }

        #endregion
    }
}