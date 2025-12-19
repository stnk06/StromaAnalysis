using Microsoft.Data.SqlClient;
using StromaAnalysis.Models;
using StromaAnalysis.ViewModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        #region RawMaterials CRUD (Сырье)

        public static List<RawMaterial> GetRawMaterials()
        {
            var materials = new List<RawMaterial>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return materials;

            string query = "SELECT MaterialID, MaterialName, UnitOfMeasure FROM dbo.RawMaterials ORDER BY MaterialName;";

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
                            materials.Add(new RawMaterial
                            {
                                MaterialID = (int)reader["MaterialID"],
                                MaterialName = (string)reader["MaterialName"],
                                UnitOfMeasure = (string)reader["UnitOfMeasure"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения списка сырья: {ex.Message}");
            }
            return materials;
        }

        public static bool SaveRawMaterial(RawMaterial material)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query;
            if (material.MaterialID == 0)
            {
                query = "INSERT INTO dbo.RawMaterials (MaterialName, UnitOfMeasure) VALUES (@MaterialName, @UnitOfMeasure);";
            }
            else
            {
                query = "UPDATE dbo.RawMaterials SET MaterialName = @MaterialName, UnitOfMeasure = @UnitOfMeasure WHERE MaterialID = @MaterialID;";
            }

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MaterialName", material.MaterialName);
                    command.Parameters.AddWithValue("@UnitOfMeasure", material.UnitOfMeasure);
                    if (material.MaterialID != 0)
                    {
                        command.Parameters.AddWithValue("@MaterialID", material.MaterialID);
                    }

                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ShowError("Ошибка: Сырье с таким названием уже существует.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка сохранения сырья: {ex.Message}");
                return false;
            }
        }

        public static bool DeleteRawMaterial(int materialId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.RawMaterials WHERE MaterialID = @MaterialID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MaterialID", materialId);
                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                ShowError("Ошибка удаления: Это сырье используется в 'Затратах на сырье'.");
                return false;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления сырья: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region MaterialCosts CRUD (Затраты на сырье)

        public static List<MaterialCostDisplay> GetMaterialCostsDisplay()
        {
            var costs = new List<MaterialCostDisplay>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return costs;

            string query = @"
                SELECT 
                    mc.CostID, mc.MaterialID, mc.CostDate, mc.CostPerUnit, mc.Notes,
                    rm.MaterialName, rm.UnitOfMeasure
                FROM dbo.MaterialCosts mc
                JOIN dbo.RawMaterials rm ON mc.MaterialID = rm.MaterialID
                ORDER BY mc.CostDate DESC;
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
                            costs.Add(new MaterialCostDisplay
                            {
                                CostID = (long)reader["CostID"],
                                MaterialID = (int)reader["MaterialID"],
                                CostDate = (DateTime)reader["CostDate"],
                                CostPerUnit = (decimal)reader["CostPerUnit"],
                                Notes = SafeGetString(reader, "Notes"),
                                MaterialName = (string)reader["MaterialName"],
                                UnitOfMeasure = (string)reader["UnitOfMeasure"]
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения затрат на сырье: {ex.Message}");
            }
            return costs;
        }

        public static List<MaterialCost> GetMaterialCosts()
        {
            var costs = new List<MaterialCost>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return costs;

            string query = "SELECT CostID, MaterialID, CostDate, CostPerUnit, Notes FROM dbo.MaterialCosts ORDER BY CostDate DESC;";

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
                            costs.Add(new MaterialCost
                            {
                                CostID = (long)reader["CostID"],
                                MaterialID = (int)reader["MaterialID"],
                                CostDate = (DateTime)reader["CostDate"],
                                CostPerUnit = (decimal)reader["CostPerUnit"],
                                Notes = SafeGetString(reader, "Notes")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения затрат на сырье: {ex.Message}");
            }
            return costs;
        }

        public static bool SaveMaterialCost(MaterialCost cost)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query;
            if (cost.CostID == 0)
            {
                query = "INSERT INTO dbo.MaterialCosts (MaterialID, CostDate, CostPerUnit, Notes) VALUES (@MaterialID, @CostDate, @CostPerUnit, @Notes);";
            }
            else
            {
                query = "UPDATE dbo.MaterialCosts SET MaterialID = @MaterialID, CostDate = @CostDate, CostPerUnit = @CostPerUnit, Notes = @Notes WHERE CostID = @CostID;";
            }

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@MaterialID", cost.MaterialID);
                    command.Parameters.AddWithValue("@CostDate", cost.CostDate);
                    command.Parameters.AddWithValue("@CostPerUnit", cost.CostPerUnit);
                    command.Parameters.AddWithValue("@Notes", (object)cost.Notes ?? DBNull.Value);
                    if (cost.CostID != 0)
                    {
                        command.Parameters.AddWithValue("@CostID", cost.CostID);
                    }

                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка сохранения затрат на сырье: {ex.Message}");
                return false;
            }
        }

        public static bool DeleteMaterialCost(long costId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.MaterialCosts WHERE CostID = @CostID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@CostID", costId);
                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления затрат на сырье: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region OverheadCosts CRUD (Накладные расходы)

        public static List<OverheadCost> GetOverheadCosts()
        {
            var costs = new List<OverheadCost>();
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return costs;

            string query = "SELECT OverheadID, CostType, CostDate, TotalAmount, Notes FROM dbo.OverheadCosts ORDER BY CostDate DESC;";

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
                            costs.Add(new OverheadCost
                            {
                                OverheadID = (long)reader["OverheadID"],
                                CostType = (string)reader["CostType"],
                                CostDate = (DateTime)reader["CostDate"],
                                TotalAmount = (decimal)reader["TotalAmount"],
                                Notes = SafeGetString(reader, "Notes")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка получения накладных расходов: {ex.Message}");
            }
            return costs;
        }

        public static bool SaveOverheadCost(OverheadCost cost)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query;
            if (cost.OverheadID == 0)
            {
                query = "INSERT INTO dbo.OverheadCosts (CostType, CostDate, TotalAmount, Notes) VALUES (@CostType, @CostDate, @TotalAmount, @Notes);";
            }
            else
            {
                query = "UPDATE dbo.OverheadCosts SET CostType = @CostType, CostDate = @CostDate, TotalAmount = @TotalAmount, Notes = @Notes WHERE OverheadID = @OverheadID;";
            }

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@CostType", cost.CostType);
                    command.Parameters.AddWithValue("@CostDate", cost.CostDate);
                    command.Parameters.AddWithValue("@TotalAmount", cost.TotalAmount);
                    command.Parameters.AddWithValue("@Notes", (object)cost.Notes ?? DBNull.Value);
                    if (cost.OverheadID != 0)
                    {
                        command.Parameters.AddWithValue("@OverheadID", cost.OverheadID);
                    }

                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка сохранения накладных расходов: {ex.Message}");
                return false;
            }
        }

        public static bool DeleteOverheadCost(long costId)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString)) return false;

            string query = "DELETE FROM dbo.OverheadCosts WHERE OverheadID = @OverheadID;";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@OverheadID", costId);
                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка удаления накладных расходов: {ex.Message}");
                return false;
            }
        }

        #endregion
    }
}