using Microsoft.Data.SqlClient;
using StromaAnalysis.Core;
using StromaAnalysis.Models;
using System;
using System.Data;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        public static (User? user, string? errorMessage) TryLogin(string login, string password)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString))
                return (null, "Строка подключения не найдена в appsettings.json.");

            string passwordHash = SecurityHelper.ComputeSha256Hash(password);
            User? user = null;

            string userQuery = "SELECT UserID, FullName, Login, IsActive FROM dbo.Users WHERE Login = @Login AND PasswordHash = @PasswordHash AND IsActive = 1;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var command = new SqlCommand(userQuery, connection))
                    {
                        command.Parameters.AddWithValue("@Login", login);
                        command.Parameters.AddWithValue("@PasswordHash", passwordHash);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                user = new User
                                {
                                    UserID = (int)reader["UserID"],
                                    FullName = (string)reader["FullName"],
                                    Login = (string)reader["Login"],
                                    IsActive = (bool)reader["IsActive"]
                                };
                            }
                        }
                    }

                    if (user != null)
                    {
                        string rolesQuery = @"
                            SELECT r.RoleName 
                            FROM dbo.Roles r
                            JOIN dbo.UserRoles ur ON r.RoleID = ur.RoleID
                            WHERE ur.UserID = @UserID;";

                        using (var roleCommand = new SqlCommand(rolesQuery, connection))
                        {
                            roleCommand.Parameters.AddWithValue("@UserID", user.UserID);
                            using (var roleReader = roleCommand.ExecuteReader())
                            {
                                while (roleReader.Read())
                                {
                                    user.Roles.Add((string)roleReader["RoleName"]);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка входа: {ex.Message}");
                return (null, ex.Message);
            }

            if (user == null)
            {
                return (null, "Неверный логин или пароль.");
            }

            return (user, null);
        }

        public static bool IsLastAdmin(int userId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return true;

            string query = @"
                SELECT COUNT(ur.UserID) 
                FROM dbo.UserRoles ur
                JOIN dbo.Roles r ON ur.RoleID = r.RoleID
                WHERE r.RoleName = N'Администратор' AND ur.UserID <> @UserID AND 
                      ur.UserID IN (SELECT UserID FROM dbo.Users WHERE IsActive = 1);
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    connection.Open();
                    var result = command.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        return (int)result == 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка проверки роли администратора: {ex.Message}");
                return true;
            }
            return true;
        }
    }
}