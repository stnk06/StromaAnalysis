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
        #region Regions CRUD

        public static List<Region> GetRegionsList()
        {
            var regions = new List<Region>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return regions;

            string query = "SELECT RegionID, RegionName FROM dbo.Regions ORDER BY RegionName;";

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
                                regions.Add(new Region
                                {
                                    RegionID = (int)reader["RegionID"],
                                    RegionName = (string)reader["RegionName"]
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения списка регионов: {ex.Message}");
            }
            return regions;
        }

        public static bool AddRegion(Region region)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "INSERT INTO dbo.Regions (RegionName) VALUES (@RegionName);";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RegionName", region.RegionName);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка добавления региона: {ex.Message}");
                return false;
            }
        }

        public static bool UpdateRegion(Region region)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "UPDATE dbo.Regions SET RegionName = @RegionName WHERE RegionID = @RegionID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RegionName", region.RegionName);
                        command.Parameters.AddWithValue("@RegionID", region.RegionID);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка обновления региона (ID: {region.RegionID}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteRegion(int regionId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.Regions WHERE RegionID = @RegionID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RegionID", regionId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ShowError("Ошибка удаления: Этот регион используется в таблице 'Продажи'.\n\nСначала удалите или измените связанные продажи.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления региона (ID: {regionId}): {ex.Message}");
                return false;
            }
        }

        #endregion
    }
}