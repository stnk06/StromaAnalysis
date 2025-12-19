using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static class ExcelExportService
    {
        private static readonly Dictionary<string, string> ColumnHeaders = new Dictionary<string, string>
        {
            { "ProductName", "Название продукта" },
            { "CategoryName", "Категория" },
            { "SKU", "Артикул" },
            { "CostPrice", "Себестоимость" },
            { "ListPrice", "Цена (прайс)" },
            { "FullName", "Ф.И.О." },
            { "Phone", "Телефон" },
            { "HireDate", "Дата приема" },
            { "RegionName", "Регион" },
            { "Description", "Описание" },
            { "Login", "Логин" },
            { "IsActive", "Активен" },
            { "RolesString", "Роли" },
            { "MetricDate", "Дата показателя" },
            { "PlanAmount", "План" },
            { "ActualAmount", "Факт" },
            { "DefectAmount", "Брак" },
            { "Notes", "Примечания" },
            { "SaleDate", "Дата продажи" },
            { "ManagerName", "Менеджер" },
            { "TotalAmount", "Сумма" },
            { "MaterialName", "Сырье" },
            { "UnitOfMeasure", "Ед. изм." },
            { "CostDate", "Дата расхода" },
            { "CostPerUnit", "Цена за ед." },
            { "CostType", "Тип расхода" }
        };

        private static DataTable ConvertToDataTable<T>(IEnumerable<T> data)
        {
            var dataTable = new DataTable(typeof(T).Name);
            var properties = TypeDescriptor.GetProperties(typeof(T));

            foreach (PropertyDescriptor prop in properties)
            {
                if (prop.Name.EndsWith("ID", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("PasswordHash"))
                {
                    continue;
                }

                dataTable.Columns.Add(prop.Name, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
            }

            foreach (T item in data)
            {
                var row = dataTable.NewRow();
                foreach (PropertyDescriptor prop in properties)
                {
                    if (prop.Name.EndsWith("ID", StringComparison.OrdinalIgnoreCase) ||
                        prop.Name.Equals("PasswordHash"))
                    {
                        continue;
                    }

                    row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
                }
                dataTable.Rows.Add(row);
            }
            return dataTable;
        }

        public static void Export<T>(IEnumerable<T> data, string defaultFileName)
        {
            if (!data.Any())
            {
                MessageBox.Show("Нет данных для экспорта.", "Экспорт в Excel", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                FileName = $"{defaultFileName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
                Filter = "Excel Workbook|*.xlsx",
                Title = "Сохранить как Excel"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var dataTable = ConvertToDataTable(data);
                        var worksheet = workbook.Worksheets.Add(dataTable, "Отчет");

                        for (int i = 1; i <= dataTable.Columns.Count; i++)
                        {
                            var cell = worksheet.Cell(1, i);
                            var originalName = cell.Value.ToString();

                            if (ColumnHeaders.TryGetValue(originalName, out string? rusName))
                            {
                                cell.Value = rusName;
                            }
                        }

                        var headerRow = worksheet.Row(1);
                        headerRow.Style.Font.Bold = true;
                        headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#007ACC");
                        headerRow.Style.Font.FontColor = XLColor.White;

                        worksheet.Columns().AdjustToContents();

                        workbook.SaveAs(dialog.FileName);
                    }

                    MessageBox.Show($"Данные успешно экспортированы в:\n{dialog.FileName}", "Экспорт завершен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при экспорте файла: {ex.Message}", "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}