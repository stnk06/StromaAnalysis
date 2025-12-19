using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static partial class DataService
    {
        private static string GetConnectionString()
        {
            try
            {
                return AppConfig.GetConnectionString();
            }
            catch (Exception ex)
            {
                ShowError($"Критическая ошибка чтения appsettings.json: {ex.Message}");
                return string.Empty;
            }
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private static T SafeGet<T>(SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            if (value == DBNull.Value)
            {
                return default(T)!;
            }
            return (T)value;
        }

        private static string? SafeGetString(SqlDataReader reader, string columnName)
        {
            var value = reader[columnName];
            if (value == DBNull.Value)
            {
                return null;
            }
            return (string)value;
        }
    }
}