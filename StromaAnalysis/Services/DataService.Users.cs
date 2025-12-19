using Microsoft.Data.SqlClient;
using StromaAnalysis.Core;
using StromaAnalysis.Models;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        public static List<User> GetUsersWithRoles()
        {
            var users = new List<User>();
            var userRoles = new Dictionary<int, List<string>>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return users;

            string query = @"
                SELECT u.UserID, u.FullName, u.Login, u.IsActive
                FROM dbo.Users u
                ORDER BY u.FullName;

                SELECT ur.UserID, r.RoleName
                FROM dbo.UserRoles ur
                JOIN dbo.Roles r ON ur.RoleID = r.RoleID;
            ";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                users.Add(new User
                                {
                                    UserID = (int)reader["UserID"],
                                    FullName = (string)reader["FullName"],
                                    Login = (string)reader["Login"],
                                    IsActive = (bool)reader["IsActive"]
                                });
                            }

                            reader.NextResult();

                            while (reader.Read())
                            {
                                int userId = (int)reader["UserID"];
                                string roleName = (string)reader["RoleName"];
                                if (!userRoles.ContainsKey(userId))
                                {
                                    userRoles[userId] = new List<string>();
                                }
                                userRoles[userId].Add(roleName);
                            }
                        }
                    }
                }

                foreach (var user in users)
                {
                    if (userRoles.ContainsKey(user.UserID))
                    {
                        user.Roles = userRoles[user.UserID];
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения пользователей: {ex.Message}");
            }
            return users;
        }

        public static List<int> GetUserRoleIds(int userId)
        {
            var roleIds = new List<int>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return roleIds;

            string query = "SELECT RoleID FROM dbo.UserRoles WHERE UserID = @UserID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            roleIds.Add((int)reader["RoleID"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения ролей пользователя: {ex.Message}");
            }
            return roleIds;
        }

        public static bool SaveUser(User user, List<int> roleIds)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        if (user.UserID == 0) // Новый пользователь
                        {
                            string userQuery = @"
                                INSERT INTO dbo.Users (FullName, Login, PasswordHash, IsActive)
                                OUTPUT INSERTED.UserID
                                VALUES (@FullName, @Login, @PasswordHash, @IsActive);
                            ";
                            using (var command = new SqlCommand(userQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@FullName", user.FullName);
                                command.Parameters.AddWithValue("@Login", user.Login);
                                command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
                                command.Parameters.AddWithValue("@IsActive", user.IsActive);
                                user.UserID = (int)command.ExecuteScalar();
                            }
                        }
                        else // Существующий пользователь (ИСПРАВЛЕННАЯ ЛОГИКА)
                        {
                            string userQuery;
                            if (!string.IsNullOrEmpty(user.PasswordHash))
                            {
                                userQuery = @"
                                    UPDATE dbo.Users
                                    SET FullName = @FullName,
                                        Login = @Login,
                                        IsActive = @IsActive,
                                        PasswordHash = @PasswordHash
                                    WHERE UserID = @UserID;
                                ";
                            }
                            else
                            {
                                userQuery = @"
                                    UPDATE dbo.Users
                                    SET FullName = @FullName,
                                        Login = @Login,
                                        IsActive = @IsActive
                                    WHERE UserID = @UserID;
                                ";
                            }

                            using (var command = new SqlCommand(userQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@FullName", user.FullName);
                                command.Parameters.AddWithValue("@Login", user.Login);
                                command.Parameters.AddWithValue("@IsActive", user.IsActive);
                                command.Parameters.AddWithValue("@UserID", user.UserID);

                                if (!string.IsNullOrEmpty(user.PasswordHash))
                                {
                                    command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
                                }

                                command.ExecuteNonQuery();
                            }

                            string deleteRolesQuery = "DELETE FROM dbo.UserRoles WHERE UserID = @UserID;";
                            using (var command = new SqlCommand(deleteRolesQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@UserID", user.UserID);
                                command.ExecuteNonQuery();
                            }
                        }

                        string insertRolesQuery = "INSERT INTO dbo.UserRoles (UserID, RoleID) VALUES (@UserID, @RoleID);";
                        foreach (int roleId in roleIds)
                        {
                            using (var command = new SqlCommand(insertRolesQuery, connection, transaction))
                            {
                                command.Parameters.AddWithValue("@UserID", user.UserID);
                                command.Parameters.AddWithValue("@RoleID", roleId);
                                command.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch (SqlException ex)
                    {
                        transaction.Rollback();
                        if (ex.Number == 2627 || ex.Number == 2601)
                        {
                            ShowError("Ошибка: Пользователь с таким логином уже существует.");
                        }
                        else
                        {
                            ShowError($"Ошибка сохранения пользователя: {ex.Message}");
                        }
                        return false;
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ShowError($"Ошибка сохранения пользователя: {ex.Message}");
                        return false;
                    }
                }
            }
        }

        public static bool DeleteUser(int userId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.Users WHERE UserID = @UserID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserID", userId);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления пользователя: {ex.Message}");
                return false;
            }
        }
    }
}