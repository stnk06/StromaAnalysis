using Microsoft.Data.SqlClient;
using StromaAnalysis.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows;

namespace StromaAnalysis.Services
{
    public class KpiData
    {
        public decimal TotalRevenue30Days { get; set; }
        public decimal TotalProduction30Days { get; set; }
        public decimal AverageDefectRate { get; set; }
        public int SalesCount30Days { get; set; }
    }

    public class ChartDataPoint
    {
        public DateTime Date { get; set; }
        public decimal Value { get; set; }
    }

    public class PieChartDataPoint
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }


    public static partial class DataService
    {
        public static KpiData GetDashboardKpiData()
        {
            var kpi = new KpiData();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return kpi;

            string query = @"
                DECLARE @30DaysAgo DATETIME2 = DATEADD(day, -30, GETDATE());

                SELECT @TotalRevenue = ISNULL(SUM(TotalAmount), 0)
                FROM dbo.Sales
                WHERE SaleDate >= @30DaysAgo;

                SELECT @TotalProduction = ISNULL(SUM(ActualAmount), 0)
                FROM dbo.ProductionMetrics
                WHERE MetricDate >= @30DaysAgo;

                SELECT @AvgDefect = ISNULL(AVG(CASE WHEN ActualAmount > 0 THEN (DefectAmount / ActualAmount) * 100 ELSE 0 END), 0)
                FROM dbo.ProductionMetrics
                WHERE MetricDate >= @30DaysAgo AND ActualAmount > 0;

                SELECT @SalesCount = COUNT(SaleID)
                FROM dbo.Sales
                WHERE SaleDate >= @30DaysAgo;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var command = new SqlCommand(query, connection))
                    {
                        var pRevenue = new SqlParameter("@TotalRevenue", SqlDbType.Decimal, 18) { Precision = 18, Scale = 2, Direction = ParameterDirection.Output };
                        var pProduction = new SqlParameter("@TotalProduction", SqlDbType.Decimal, 18) { Precision = 18, Scale = 3, Direction = ParameterDirection.Output };
                        var pAvgDefect = new SqlParameter("@AvgDefect", SqlDbType.Decimal, 18) { Precision = 18, Scale = 2, Direction = ParameterDirection.Output };
                        var pSalesCount = new SqlParameter("@SalesCount", SqlDbType.Int) { Direction = ParameterDirection.Output };

                        command.Parameters.AddRange(new[] { pRevenue, pProduction, pAvgDefect, pSalesCount });

                        command.ExecuteNonQuery();

                        kpi.TotalRevenue30Days = (decimal)pRevenue.Value;
                        kpi.TotalProduction30Days = (decimal)pProduction.Value;
                        kpi.AverageDefectRate = (decimal)pAvgDefect.Value;
                        kpi.SalesCount30Days = (int)pSalesCount.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения KPI для дашборда: {ex.Message}");
            }
            return kpi;
        }

        public static List<ChartDataPoint> GetSalesDynamics()
        {
            var data = new List<ChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            string query = @"
                SELECT 
                    CAST(SaleDate AS DATE) AS SaleDay,
                    SUM(TotalAmount) AS DailyRevenue
                FROM dbo.Sales
                WHERE SaleDate >= DATEADD(day, -30, GETDATE())
                GROUP BY CAST(SaleDate AS DATE)
                ORDER BY SaleDay;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            data.Add(new ChartDataPoint
                            {
                                Date = (DateTime)reader["SaleDay"],
                                Value = (decimal)reader["DailyRevenue"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения динамики продаж: {ex.Message}");
            }
            return data;
        }

        public static List<PieChartDataPoint> GetTop5Products()
        {
            var data = new List<PieChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            string query = @"
                SELECT TOP 5
                    p.ProductName,
                    SUM(si.TotalAmount) AS TotalRevenue
                FROM dbo.SaleItems si
                JOIN dbo.ProductionMetrics pm ON si.MetricID = pm.MetricID
                JOIN dbo.Products p ON pm.ProductID = p.ProductID
                GROUP BY p.ProductName
                ORDER BY TotalRevenue DESC;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            data.Add(new PieChartDataPoint
                            {
                                Label = (string)reader["ProductName"],
                                Value = (decimal)reader["TotalRevenue"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения Топ-5 продуктов: {ex.Message}");
            }
            return data;
        }

        private static void AddFiltering(StringBuilder queryBuilder, List<SqlParameter> parameters, DateTime? startDate, DateTime? endDate, int? productId, int? managerId, int? regionId)
        {
            var whereClauses = new List<string>();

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
        }

        public static List<PieChartDataPoint> GetSalesByManager(DateTime? startDate, DateTime? endDate, int? productId, int? managerId, int? regionId)
        {
            var data = new List<PieChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    m.FullName,");
            queryBuilder.AppendLine("    ISNULL(SUM(s.TotalAmount), 0) AS TotalRevenue");
            queryBuilder.AppendLine("FROM dbo.Sales s");
            queryBuilder.AppendLine("JOIN dbo.Managers m ON s.ManagerID = m.ManagerID");

            var parameters = new List<SqlParameter>();
            AddFiltering(queryBuilder, parameters, startDate, endDate, null, managerId, regionId);

            queryBuilder.AppendLine("GROUP BY m.FullName");
            queryBuilder.AppendLine("ORDER BY TotalRevenue DESC;");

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
                                Label = (string)reader["FullName"],
                                Value = (decimal)reader["TotalRevenue"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения продаж по менеджерам: {ex.Message}");
            }
            return data;
        }

        public static List<PieChartDataPoint> GetSalesByRegion(DateTime? startDate, DateTime? endDate, int? productId, int? managerId, int? regionId)
        {
            var data = new List<PieChartDataPoint>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return data;

            var queryBuilder = new StringBuilder();
            queryBuilder.AppendLine("SELECT ");
            queryBuilder.AppendLine("    r.RegionName,");
            queryBuilder.AppendLine("    ISNULL(SUM(s.TotalAmount), 0) AS TotalRevenue");
            queryBuilder.AppendLine("FROM dbo.Sales s");
            queryBuilder.AppendLine("JOIN dbo.Regions r ON s.RegionID = r.RegionID");

            var parameters = new List<SqlParameter>();
            AddFiltering(queryBuilder, parameters, startDate, endDate, null, managerId, regionId);

            queryBuilder.AppendLine("GROUP BY r.RegionName");
            queryBuilder.AppendLine("ORDER BY TotalRevenue DESC;");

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
                                Label = (string)reader["RegionName"],
                                Value = (decimal)reader["TotalRevenue"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения продаж по регионам: {ex.Message}");
            }
            return data;
        }
    }
}