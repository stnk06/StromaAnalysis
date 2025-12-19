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
        #region Roles CRUD

        public static List<Role> GetRoles()
        {
            var roles = new List<Role>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return roles;

            string query = "SELECT RoleID, RoleName FROM dbo.Roles ORDER BY RoleName;";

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
                                roles.Add(new Role
                                {
                                    RoleID = (int)reader["RoleID"],
                                    RoleName = (string)reader["RoleName"]
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения списка ролей: {ex.Message}");
            }

            return roles;
        }

        #endregion
    }
}