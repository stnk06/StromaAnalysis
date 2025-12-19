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
        #region Managers CRUD

        public static List<Manager> GetManagersList()
        {
            var managers = new List<Manager>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return managers;

            string query = "SELECT ManagerID, FullName, HireDate, Phone FROM dbo.Managers ORDER BY FullName;";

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
                                managers.Add(new Manager
                                {
                                    ManagerID = (int)reader["ManagerID"],
                                    FullName = (string)reader["FullName"],
                                    HireDate = SafeGet<DateTime?>(reader, "HireDate"),
                                    Phone = SafeGetString(reader, "Phone")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения списка менеджеров: {ex.Message}");
            }
            return managers;
        }

        public static bool AddManager(Manager manager)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "INSERT INTO dbo.Managers (FullName, HireDate, Phone) VALUES (@FullName, @HireDate, @Phone);";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@FullName", manager.FullName);
                        command.Parameters.AddWithValue("@HireDate", (object)manager.HireDate ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Phone", (object)manager.Phone ?? DBNull.Value);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка добавления менеджера: {ex.Message}");
                return false;
            }
        }

        public static bool UpdateManager(Manager manager)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = @"
                UPDATE dbo.Managers
                SET FullName = @FullName,
                    HireDate = @HireDate,
                    Phone = @Phone
                WHERE ManagerID = @ManagerID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@FullName", manager.FullName);
                        command.Parameters.AddWithValue("@HireDate", (object)manager.HireDate ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Phone", (object)manager.Phone ?? DBNull.Value);
                        command.Parameters.AddWithValue("@ManagerID", manager.ManagerID);

                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка обновления менеджера (ID: {manager.ManagerID}): {ex.Message}");
                return false;
            }
        }

        public static bool DeleteManager(int managerId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.Managers WHERE ManagerID = @ManagerID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ManagerID", managerId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ShowError("Ошибка удаления: Этот менеджер используется в таблице 'Продажи'.\n\nСначала удалите или измените связанные продажи.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления менеджера (ID: {managerId}): {ex.Message}");
                return false;
            }
        }

        #endregion
    }
}