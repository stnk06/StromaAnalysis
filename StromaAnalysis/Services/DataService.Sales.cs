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
    public class FullSaleDetails
    {
        public Sale SaleHeader { get; set; } = new Sale();
        public Manager Manager { get; set; } = new Manager();
        public Region Region { get; set; } = new Region();
        public List<SaleItemDisplay> Items { get; set; } = new List<SaleItemDisplay>();
    }

    public static partial class DataService
    {
        public static List<SaleDisplay> GetSalesDisplay(DateTime? startDate, DateTime? endDate, int? managerId, int? regionId)
        {
            var sales = new List<SaleDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return sales;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    s.SaleID, s.SaleDate, s.TotalAmount,");
            queryBuilder.AppendLine("    m.FullName AS ManagerName,");
            queryBuilder.AppendLine("    r.RegionName");
            queryBuilder.AppendLine("FROM dbo.Sales s");
            queryBuilder.AppendLine("LEFT JOIN dbo.Managers m ON s.ManagerID = m.ManagerID");
            queryBuilder.AppendLine("LEFT JOIN dbo.Regions r ON s.RegionID = r.RegionID");

            var whereClauses = new List<string>();
            var parameters = new List<SqlParameter>();

            if (startDate.HasValue)
            {
                whereClauses.Add("s.SaleDate >= @StartDate");
                parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime2) { Value = startDate.Value.Date });
            }

            if (endDate.HasValue)
            {
                whereClauses.Add("s.SaleDate <= @EndDate");
                parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime2) { Value = endDate.Value.Date.AddDays(1).AddTicks(-1) });
            }

            if (managerId.HasValue)
            {
                whereClauses.Add("s.ManagerID = @ManagerID");
                parameters.Add(new SqlParameter("@ManagerID", SqlDbType.Int) { Value = managerId.Value });
            }

            if (regionId.HasValue)
            {
                whereClauses.Add("s.RegionID = @RegionID");
                parameters.Add(new SqlParameter("@RegionID", SqlDbType.Int) { Value = regionId.Value });
            }

            if (whereClauses.Count > 0)
            {
                queryBuilder.AppendLine("WHERE " + string.Join(" AND ", whereClauses));
            }

            queryBuilder.AppendLine("ORDER BY s.SaleDate DESC;");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(queryBuilder.ToString(), connection))
                    {
                        command.Parameters.AddRange(parameters.ToArray());
                        connection.Open();
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                sales.Add(new SaleDisplay
                                {
                                    SaleID = (long)reader["SaleID"],
                                    SaleDate = (DateTime)reader["SaleDate"],
                                    TotalAmount = (decimal)reader["TotalAmount"],
                                    ManagerName = SafeGetString(reader, "ManagerName"),
                                    RegionName = SafeGetString(reader, "RegionName")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения продаж: {ex.Message}");
            }

            return sales;
        }

        public static bool DeleteSale(long saleId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.Sales WHERE SaleID = @SaleID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SaleID", saleId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления продажи (ID: {saleId}): {ex.Message}");
                return false;
            }
        }

        public static decimal GetBatchStockBalance(long metricId)
        {
            decimal totalProduced = 0;
            decimal totalSold = 0;
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return 0;

            string queryProduced = "SELECT ISNULL(SUM(ActualAmount), 0) FROM dbo.ProductionMetrics WHERE MetricID = @MetricID;";
            string querySold = "SELECT ISNULL(SUM(Quantity), 0) FROM dbo.SaleItems WHERE MetricID = @MetricID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    using (var command = new SqlCommand(queryProduced, connection))
                    {
                        command.Parameters.AddWithValue("@MetricID", metricId);
                        var result = command.ExecuteScalar();

                        if (result != DBNull.Value) totalProduced = (decimal)result;
                    }

                    using (var command = new SqlCommand(querySold, connection))
                    {
                        command.Parameters.AddWithValue("@MetricID", metricId);
                        var result = command.ExecuteScalar();
                        if (result != DBNull.Value) totalSold = (decimal)result;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения остатка по партии (MetricID: {metricId}): {ex.Message}");
                return 0;
            }

            return totalProduced - totalSold;
        }

        public static List<ProductionMetricDisplay> GetAvailableBatches()
        {
            return GetAvailableBatchesForSale(0);
        }

        public static List<ProductionMetricDisplay> GetAvailableBatchesForSale(long saleId)
        {
            var batches = new List<ProductionMetricDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return batches;

            string query = @"
                SELECT 
                    pm.MetricID, pm.ProductID, pm.MetricDate, pm.PlanAmount, pm.ActualAmount, pm.DefectAmount, pm.Notes,
                    p.ProductName, p.ListPrice,
                    (pm.ActualAmount - ISNULL(s.SoldQuantity, 0)) AS AvailableStock
                FROM dbo.ProductionMetrics pm
                JOIN dbo.Products p ON pm.ProductID = p.ProductID
                LEFT JOIN (
                    SELECT MetricID, SUM(Quantity) AS SoldQuantity
                    FROM dbo.SaleItems
                    WHERE SaleID <> @SaleID 
                    GROUP BY MetricID
                ) s ON pm.MetricID = s.MetricID
                WHERE (pm.ActualAmount - ISNULL(s.SoldQuantity, 0)) > 0
                ORDER BY pm.MetricDate DESC;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@SaleID", saleId);
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            batches.Add(new ProductionMetricDisplay
                            {
                                MetricID = (long)reader["MetricID"],
                                ProductID = (int)reader["ProductID"],
                                ProductName = (string)reader["ProductName"],
                                MetricDate = (DateTime)reader["MetricDate"],
                                PlanAmount = (decimal)reader["PlanAmount"],
                                ActualAmount = (decimal)reader["ActualAmount"],
                                DefectAmount = (decimal)reader["DefectAmount"],
                                Notes = SafeGetString(reader, "Notes"),
                                ListPrice = (decimal)reader["ListPrice"],
                                AvailableStock = (decimal)reader["AvailableStock"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения доступных партий: {ex.Message}");
            }
            return batches;
        }

        public static List<SaleItemDisplay> GetSaleItemsForSale(long saleId)
        {
            var items = new List<SaleItemDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return items;

            string query = @"
                SELECT 
                    si.SaleItemID, si.SaleID, si.MetricID, si.Quantity, si.UnitPrice,
                    p.ProductName,
                    pm.MetricDate AS BatchDate
                FROM dbo.SaleItems si
                JOIN dbo.ProductionMetrics pm ON si.MetricID = pm.MetricID
                JOIN dbo.Products p ON pm.ProductID = p.ProductID
                WHERE si.SaleID = @SaleID;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@SaleID", saleId);
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new SaleItemDisplay
                            {
                                SaleItemID = (long)reader["SaleItemID"],
                                SaleID = (long)reader["SaleID"],
                                MetricID = (long)reader["MetricID"],
                                Quantity = (decimal)reader["Quantity"],
                                UnitPrice = (decimal)reader["UnitPrice"],
                                ProductName = (string)reader["ProductName"],
                                BatchDate = (DateTime)reader["BatchDate"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения позиций продажи (SaleID: {saleId}): {ex.Message}");
            }
            return items;
        }

        public static FullSaleDetails? GetFullSaleDetails(long saleId)
        {
            var details = new FullSaleDetails();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return null;

            string query = @"
                SELECT s.SaleID, s.ManagerID, s.RegionID, s.SaleDate, s.TotalAmount FROM dbo.Sales s WHERE SaleID = @SaleID;
                
                SELECT m.ManagerID, m.FullName, m.HireDate, m.Phone FROM dbo.Managers m
                JOIN dbo.Sales s ON m.ManagerID = s.ManagerID
                WHERE s.SaleID = @SaleID;

                SELECT r.RegionID, r.RegionName FROM dbo.Regions r
                JOIN dbo.Sales s ON r.RegionID = s.RegionID
                WHERE s.SaleID = @SaleID;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SaleID", saleId);
                        connection.Open();
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                details.SaleHeader = new Sale
                                {
                                    SaleID = (long)reader["SaleID"],
                                    ManagerID = (int)reader["ManagerID"],
                                    RegionID = (int)reader["RegionID"],
                                    SaleDate = (DateTime)reader["SaleDate"],
                                    TotalAmount = (decimal)reader["TotalAmount"]
                                };
                            }

                            reader.NextResult();
                            if (reader.Read())
                            {
                                details.Manager = new Manager
                                {
                                    ManagerID = (int)reader["ManagerID"],
                                    FullName = (string)reader["FullName"],
                                    HireDate = SafeGet<DateTime?>(reader, "HireDate"),
                                    Phone = SafeGetString(reader, "Phone")
                                };
                            }

                            reader.NextResult();
                            if (reader.Read())
                            {
                                details.Region = new Region
                                {
                                    RegionID = (int)reader["RegionID"],
                                    RegionName = (string)reader["RegionName"]
                                };
                            }
                        }
                    }
                }

                details.Items = GetSaleItemsForSale(saleId);

                return details;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения полной информации о продаже: {ex.Message}");
                return null;
            }
        }

        public static bool SaveSaleTransaction(Sale sale, List<SaleItem> items)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    string saleQuery;
                    long saleId = sale.SaleID;

                    try
                    {
                        if (sale.SaleID == 0)
                        {
                            saleQuery = @"
                                INSERT INTO dbo.Sales (ManagerID, RegionID, SaleDate, TotalAmount)
                                OUTPUT INSERTED.SaleID
                                VALUES (@ManagerID, @RegionID, @SaleDate, @TotalAmount);";
                        }
                        else
                        {
                            saleQuery = @"
                                UPDATE dbo.Sales
                                SET ManagerID = @ManagerID,
                                    RegionID = @RegionID,
                                    SaleDate = @SaleDate,
                                    TotalAmount = @TotalAmount
                                WHERE SaleID = @SaleID;

                                DELETE FROM dbo.SaleItems WHERE SaleID = @SaleID;
                                SELECT @SaleID;
                            ";
                        }

                        using (var saleCommand = new SqlCommand(saleQuery, connection, transaction))
                        {
                            saleCommand.Parameters.AddWithValue("@ManagerID", sale.ManagerID);
                            saleCommand.Parameters.AddWithValue("@RegionID", sale.RegionID);
                            saleCommand.Parameters.AddWithValue("@SaleDate", sale.SaleDate);
                            saleCommand.Parameters.AddWithValue("@TotalAmount", sale.TotalAmount);
                            if (sale.SaleID != 0)
                            {
                                saleCommand.Parameters.AddWithValue("@SaleID", sale.SaleID);
                            }

                            var result = saleCommand.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                            {
                                saleId = (long)result;
                            }
                        }

                        string itemQuery = @"
                            INSERT INTO dbo.SaleItems (SaleID, MetricID, Quantity, UnitPrice)
                            VALUES (@SaleID, @MetricID, @Quantity, @UnitPrice);";

                        foreach (var item in items)
                        {
                            using (var itemCommand = new SqlCommand(itemQuery, connection, transaction))
                            {
                                itemCommand.Parameters.AddWithValue("@SaleID", saleId);
                                itemCommand.Parameters.AddWithValue("@MetricID", item.MetricID);
                                itemCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                                itemCommand.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                                itemCommand.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ShowError($"Ошибка сохранения транзакции продажи: {ex.Message}");
                        return false;
                    }
                }
            }
        }
    }
}