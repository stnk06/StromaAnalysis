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
        private static void AddProductionFiltering(StringBuilder queryBuilder, List<SqlParameter> parameters, DateTime? startDate, DateTime? endDate, int? productId)
        {
            var whereClauses = new List<string>();

            if (startDate.HasValue)
            {
                whereClauses.Add("pm.MetricDate >= @StartDate");
                parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime2) { Value = startDate.Value.Date });
            }

            if (endDate.HasValue)
            {
                whereClauses.Add("pm.MetricDate <= @EndDate");
                parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime2) { Value = endDate.Value.Date.AddDays(1).AddTicks(-1) });
            }

            if (productId.HasValue)
            {
                whereClauses.Add("pm.ProductID = @ProductID");
                parameters.Add(new SqlParameter("@ProductID", SqlDbType.Int) { Value = productId.Value });
            }

            if (whereClauses.Count > 0)
            {
                queryBuilder.AppendLine("WHERE " + string.Join(" AND ", whereClauses));
            }
        }

        #region ProductionMetrics CRUD

        public static List<ProductionMetricDisplay> GetProductionMetricsDisplay(DateTime? startDate, DateTime? endDate, int? productId)
        {
            var metrics = new List<ProductionMetricDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return metrics;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    pm.*,");
            queryBuilder.AppendLine("    p.ProductName, p.ListPrice");
            queryBuilder.AppendLine("FROM dbo.ProductionMetrics pm");
            queryBuilder.AppendLine("LEFT JOIN dbo.Products p ON pm.ProductID = p.ProductID");

            var parameters = new List<SqlParameter>();
            AddProductionFiltering(queryBuilder, parameters, startDate, endDate, productId);

            queryBuilder.AppendLine("ORDER BY pm.MetricDate DESC;");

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
                                metrics.Add(new ProductionMetricDisplay
                                {
                                    MetricID = (long)reader["MetricID"],
                                    ProductID = (int)reader["ProductID"],
                                    MetricDate = (DateTime)reader["MetricDate"],
                                    PlanAmount = (decimal)reader["PlanAmount"],
                                    ActualAmount = (decimal)reader["ActualAmount"],
                                    DefectAmount = (decimal)reader["DefectAmount"],
                                    Notes = SafeGetString(reader, "Notes"),
                                    ProductName = SafeGetString(reader, "ProductName"),
                                    ListPrice = (decimal)reader["ListPrice"]
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения показателей производства: {ex.Message}");
            }

            return metrics;
        }

        public static bool AddProductionMetric(ProductionMetric metric)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                INSERT INTO dbo.ProductionMetrics (ProductID, MetricDate, PlanAmount, ActualAmount, DefectAmount, Notes)
                VALUES (@ProductID, @MetricDate, @PlanAmount, @ActualAmount, @DefectAmount, @Notes);";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductID", metric.ProductID);
                        command.Parameters.AddWithValue("@MetricDate", metric.MetricDate);
                        command.Parameters.AddWithValue("@PlanAmount", metric.PlanAmount);
                        command.Parameters.AddWithValue("@ActualAmount", metric.ActualAmount);
                        command.Parameters.AddWithValue("@DefectAmount", metric.DefectAmount);
                        command.Parameters.AddWithValue("@Notes", (object)metric.Notes ?? DBNull.Value);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка добавления показателя производства: {ex.Message}");
                return false;
            }
        }

        public static bool UpdateProductionMetric(ProductionMetric metric)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                UPDATE dbo.ProductionMetrics
                SET ProductID = @ProductID,
                    MetricDate = @MetricDate,
                    PlanAmount = @PlanAmount,
                    ActualAmount = @ActualAmount,
                    DefectAmount = @DefectAmount,
                    Notes = @Notes
                WHERE MetricID = @MetricID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ProductID", metric.ProductID);
                        command.Parameters.AddWithValue("@MetricDate", metric.MetricDate);
                        command.Parameters.AddWithValue("@PlanAmount", metric.PlanAmount);
                        command.Parameters.AddWithValue("@ActualAmount", metric.ActualAmount);
                        command.Parameters.AddWithValue("@DefectAmount", metric.DefectAmount);
                        command.Parameters.AddWithValue("@Notes", (object)metric.Notes ?? DBNull.Value);
                        command.Parameters.AddWithValue("@MetricID", metric.MetricID);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка обновления показателя (ID: {metric.MetricID}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteProductionMetric(long metricId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.ProductionMetrics WHERE MetricID = @MetricID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@MetricID", metricId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления показателя (ID: {metricId}): {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Production Analytics

        public static List<PieChartDataPoint> GetProductionByProduct(DateTime? startDate, DateTime? endDate, int? productId)
        {
            var data = new List<PieChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    p.ProductName,");
            queryBuilder.AppendLine("    ISNULL(SUM(pm.ActualAmount), 0) AS TotalActual");
            queryBuilder.AppendLine("FROM dbo.ProductionMetrics pm");
            queryBuilder.AppendLine("JOIN dbo.Products p ON pm.ProductID = p.ProductID");

            var parameters = new List<SqlParameter>();
            AddProductionFiltering(queryBuilder, parameters, startDate, endDate, productId);

            queryBuilder.AppendLine("GROUP BY p.ProductName");
            queryBuilder.AppendLine("ORDER BY TotalActual DESC;");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(queryBuilder.ToString(), connection))
                {
                    command.Parameters.AddRange(parameters.ToArray());
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            data.Add(new PieChartDataPoint
                            {
                                Label = (string)reader["ProductName"],
                                Value = (decimal)reader["TotalActual"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения производства по продуктам: {ex.Message}");
            }
            return data;
        }

        public static List<ChartDataPoint> GetProductionDynamics(DateTime? startDate, DateTime? endDate, int? productId)
        {
            var data = new List<ChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    CAST(pm.MetricDate AS DATE) AS MetricDay,");
            queryBuilder.AppendLine("    ISNULL(SUM(pm.ActualAmount), 0) AS TotalActual,");
            queryBuilder.AppendLine("    ISNULL(SUM(pm.PlanAmount), 0) AS TotalPlan,");
            queryBuilder.AppendLine("    ISNULL(SUM(pm.DefectAmount), 0) AS TotalDefect");
            queryBuilder.AppendLine("FROM dbo.ProductionMetrics pm");

            var parameters = new List<SqlParameter>();

            var effectiveStartDate = startDate ?? DateTime.Now.AddDays(-30);
            var effectiveEndDate = endDate ?? DateTime.Now;

            queryBuilder.AppendLine("WHERE pm.MetricDate >= @StartDate AND pm.MetricDate <= @EndDate");
            parameters.Add(new SqlParameter("@StartDate", SqlDbType.DateTime2) { Value = effectiveStartDate.Date });
            parameters.Add(new SqlParameter("@EndDate", SqlDbType.DateTime2) { Value = effectiveEndDate.Date.AddDays(1).AddTicks(-1) });

            if (productId.HasValue)
            {
                queryBuilder.AppendLine("  AND pm.ProductID = @ProductID");
                parameters.Add(new SqlParameter("@ProductID", SqlDbType.Int) { Value = productId.Value });
            }

            queryBuilder.AppendLine("GROUP BY CAST(pm.MetricDate AS DATE)");
            queryBuilder.AppendLine("ORDER BY MetricDay;");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(queryBuilder.ToString(), connection))
                {
                    command.Parameters.AddRange(parameters.ToArray());
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            data.Add(new ChartDataPoint
                            {
                                Date = (DateTime)reader["MetricDay"],
                                Value = (decimal)reader["TotalActual"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения динамики производства: {ex.Message}");
            }
            return data;
        }

        #endregion
    }
}