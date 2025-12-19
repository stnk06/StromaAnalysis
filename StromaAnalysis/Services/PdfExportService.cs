using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StromaAnalysis.Models;
using StromaAnalysis.ViewModels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace StromaAnalysis.Services
{
    public static class PdfExportService
    {
        private static byte[]? GetLogoData()
        {
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Resources", "logo.png");
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
                // Логотип не критичен, можно без него
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void GenerateSaleInvoice(Sale sale, Manager manager, Region region, List<SaleItemDisplay> items)
        {
            var dialog = new SaveFileDialog
            {
                FileName = $"Накладная_№{sale.SaleID}_{sale.SaleDate:yyyy_MM_dd}.pdf",
                Filter = "PDF Document|*.pdf",
                Title = "Сохранить накладную как PDF"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    QuestPDF.Settings.License = LicenseType.Community;
                    byte[]? logoData = GetLogoData();

                    var document = new SaleInvoiceDocument(sale, manager, region, items, logoData);
                    document.GeneratePdf(dialog.FileName);

                    MessageBox.Show($"Накладная успешно сохранена:\n{dialog.FileName}", "Экспорт PDF завершен", MessageBoxButton.OK, MessageBoxImage.Information);

                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при создании PDF: {ex.Message}", "Ошибка PDF", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public static void GenerateProductionReport(DateTime startDate, DateTime endDate, List<ProductionMetricDisplay> metrics)
        {
            var dialog = new SaveFileDialog
            {
                FileName = $"Отчет_Производство_{startDate:yyyy_MM_dd}_по_{endDate:yyyy_MM_dd}.pdf",
                Filter = "PDF Document|*.pdf",
                Title = "Сохранить отчет как PDF"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    QuestPDF.Settings.License = LicenseType.Community;
                    byte[]? logoData = GetLogoData();

                    var document = new ProductionReportDocument(startDate, endDate, metrics, logoData);
                    document.GeneratePdf(dialog.FileName);

                    MessageBox.Show($"Отчет успешно сохранен:\n{dialog.FileName}", "Экспорт PDF завершен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при создании PDF: {ex.Message}", "Ошибка PDF", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public static void GenerateDashboardReport(KpiData kpi, List<ChartDataPoint> salesDynamics, List<PieChartDataPoint> topProducts, byte[]? salesDynamicsImage, byte[]? topProductsImage)
        {
            var dialog = new SaveFileDialog
            {
                FileName = $"Статистика_Отчет_{DateTime.Now:yyyy_MM_dd}.pdf",
                Filter = "PDF Document|*.pdf",
                Title = "Сохранить отчет с дашборда как PDF"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    QuestPDF.Settings.License = LicenseType.Community;
                    byte[]? logoData = GetLogoData();

                    var document = new DashboardReportDocument(kpi, salesDynamics, topProducts, salesDynamicsImage, topProductsImage, logoData);
                    document.GeneratePdf(dialog.FileName);

                    MessageBox.Show($"Отчет успешно сохранен:\n{dialog.FileName}", "Экспорт PDF завершен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при создании PDF: {ex.Message}", "Ошибка PDF", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    internal class SaleInvoiceDocument : IDocument
    {
        private readonly Sale _sale;
        private readonly Manager _manager;
        private readonly Region _region;
        private readonly List<SaleItemDisplay> _items;
        private readonly byte[]? _logoData;

        public SaleInvoiceDocument(Sale sale, Manager manager, Region region, List<SaleItemDisplay> items, byte[]? logoData)
        {
            _sale = sale;
            _manager = manager;
            _region = region;
            _items = items;
            _logoData = logoData;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.DefaultTextStyle(x => x.FontFamily("Calibri"));
                    page.Margin(50);

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(ComposeContent);
                    page.Footer().Element(ComposeFooter);
                });
        }

        private void ComposeHeader(IContainer container)
        {
            var titleStyle = TextStyle.Default.FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);

            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text($"Товарная накладная №{_sale.SaleID}", titleStyle);

                    column.Item().Text(text =>
                    {
                        text.Span("Дата: ").SemiBold();
                        text.Span($"{_sale.SaleDate:dd.MM.yyyy HH:mm}");
                    });
                });

                row.ConstantItem(100).Column(col =>
                {
                    if (_logoData != null)
                    {
                        col.Item().Image(_logoData).FitArea();
                    }
                    else
                    {
                        col.Item().Text($"ООО \"Комбинат 'СТРОМА'\"");
                    }
                });
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingVertical(40).Column(column =>
            {
                column.Spacing(20);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Ответственный менеджер").SemiBold();
                        col.Item().Text(_manager.FullName);
                        col.Item().Text(_manager.Phone);
                    });

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Регион/Клиент").SemiBold();
                        col.Item().Text(_region.RegionName);
                    });
                });

                column.Item().Element(ComposeTable);

                column.Item().AlignRight().Text($"Итого: {_sale.TotalAmount:C2}", TextStyle.Default.FontSize(14).Bold());
            });
        }

        private void ComposeTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(25);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1.5f);
                });

                table.Header(header =>
                {
                    header.Cell().Text("#");
                    header.Cell().Text("Наименование (Партия)");
                    header.Cell().Text("Цена за шт.");
                    header.Cell().Text("Кол-во");
                    header.Cell().Text("Сумма");

                    header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).Padding(5);
                });

                int index = 1;
                foreach (var item in _items)
                {
                    table.Cell().Element(CellStyle).Text($"{index++}");
                    table.Cell().Element(CellStyle).Column(col =>
                    {
                        col.Item().Text(item.ProductName).SemiBold();
                        col.Item().Text($"Партия от {item.BatchDate:dd.MM.yyyy} (ID: {item.MetricID})").FontSize(9).FontColor(Colors.Grey.Medium);
                    });
                    table.Cell().Element(CellStyle).Text($"{item.UnitPrice:C2}");
                    table.Cell().Element(CellStyle).Text($"{item.Quantity:N2}");
                    table.Cell().Element(CellStyle).AlignRight().Text($"{item.TotalAmount:C2}");
                }

                static IContainer CellStyle(IContainer container)
                {
                    return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
                }
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text(text =>
            {
                text.Span("Страница ");
                text.CurrentPageNumber();
                text.Span(" из ");
                text.TotalPages();
            });
        }
    }

    internal class ProductionReportDocument : IDocument
    {
        private readonly DateTime _startDate;
        private readonly DateTime _endDate;
        private readonly List<ProductionMetricDisplay> _metrics;
        private readonly byte[]? _logoData;

        public ProductionReportDocument(DateTime startDate, DateTime endDate, List<ProductionMetricDisplay> metrics, byte[]? logoData)
        {
            _startDate = startDate;
            _endDate = endDate;
            _metrics = metrics;
            _logoData = logoData;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.DefaultTextStyle(x => x.FontFamily("Calibri"));
                    page.Margin(50);

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(ComposeContent);
                    page.Footer().Element(ComposeFooter);
                });
        }

        private void ComposeHeader(IContainer container)
        {
            var titleStyle = TextStyle.Default.FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);

            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Отчет о производстве", titleStyle);
                    column.Item().Text(text =>
                    {
                        text.Span("Период с: ").SemiBold();
                        text.Span($"{_startDate:dd.MM.yyyy}");
                        text.Span(" по: ").SemiBold();
                        text.Span($"{_endDate:dd.MM.yyyy}");
                    });
                });

                row.ConstantItem(100).Column(col =>
                {
                    if (_logoData != null)
                    {
                        col.Item().Image(_logoData).FitArea();
                    }
                    else
                    {
                        col.Item().Text($"ООО \"Комбинат 'СТРОМА'\"");
                    }
                });
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingVertical(20).Column(column =>
            {
                // Группировка по дате
                var groups = _metrics
                    .GroupBy(x => x.MetricDate.Date)
                    .OrderBy(g => g.Key);

                foreach (var group in groups)
                {
                    column.Item().PaddingBottom(15).Element(c => ComposeDateGroup(c, group));
                }

                // Общий итог в конце
                column.Item().PaddingTop(10).Element(ComposeGrandTotal);
            });
        }

        private void ComposeDateGroup(IContainer container, IGrouping<DateTime, ProductionMetricDisplay> group)
        {
            container.Column(col =>
            {
                // Заголовок даты (фон, дата, день недели)
                col.Item().Background(Colors.Grey.Lighten4)
                   .BorderBottom(1).BorderColor(Colors.Grey.Medium)
                   .Padding(5)
                   .Text($"{group.Key:dd MMMM yyyy, dddd}")
                   .FontSize(12).Bold().FontColor(Colors.Blue.Darken2);

                // Таблица данных за этот день
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3); // Продукт
                        columns.RelativeColumn(1); // План
                        columns.RelativeColumn(1); // Факт
                        columns.RelativeColumn(1); // Брак
                        columns.RelativeColumn(2); // Примечания
                    });

                    // Заголовки таблицы
                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Text("Продукт").FontSize(10).SemiBold();
                        header.Cell().Element(CellStyle).AlignRight().Text("План (шт.)").FontSize(10).SemiBold();
                        header.Cell().Element(CellStyle).AlignRight().Text("Факт (шт.)").FontSize(10).SemiBold();
                        header.Cell().Element(CellStyle).AlignRight().Text("Брак (шт.)").FontSize(10).SemiBold();
                        header.Cell().Element(CellStyle).Text("Прим.").FontSize(10).SemiBold();

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);
                    });

                    // Строки таблицы
                    foreach (var item in group)
                    {
                        table.Cell().Element(CellStyle).Text($"{item.ProductName}").FontSize(10);
                        table.Cell().Element(CellStyle).AlignRight().Text($"{item.PlanAmount:N0}").FontSize(10);
                        table.Cell().Element(CellStyle).AlignRight().Text($"{item.ActualAmount:N0}").FontSize(10);

                        // Выделяем брак красным, если он есть
                        var defectStyle = item.DefectAmount > 0 ? TextStyle.Default.FontColor(Colors.Red.Medium) : TextStyle.Default;
                        table.Cell().Element(CellStyle).AlignRight().Text($"{item.DefectAmount:N0}").Style(defectStyle).FontSize(10);

                        table.Cell().Element(CellStyle).Text(item.Notes ?? "-").FontSize(9).FontColor(Colors.Grey.Darken1);

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten4).PaddingVertical(3).PaddingHorizontal(2);
                    }
                });

                // Итоги за день
                var dayPlan = group.Sum(x => x.PlanAmount);
                var dayActual = group.Sum(x => x.ActualAmount);
                var dayDefect = group.Sum(x => x.DefectAmount);

                col.Item().Background(Colors.Grey.Lighten5).Padding(3).Row(row =>
                {
                    row.RelativeItem(3).AlignRight().Text("Итого за день:").FontSize(9).Bold();
                    row.RelativeItem(1).AlignRight().Text($"{dayPlan:N0}").FontSize(9).Bold();
                    row.RelativeItem(1).AlignRight().Text($"{dayActual:N0}").FontSize(9).Bold();
                    row.RelativeItem(1).AlignRight().Text($"{dayDefect:N0}").FontSize(9).Bold();
                    row.RelativeItem(2); // Пустое место под примечания
                });
            });
        }

        private void ComposeGrandTotal(IContainer container)
        {
            var totalPlan = _metrics.Sum(x => x.PlanAmount);
            var totalActual = _metrics.Sum(x => x.ActualAmount);
            var totalDefect = _metrics.Sum(x => x.DefectAmount);
            decimal defectRate = (totalActual > 0) ? (totalDefect / totalActual) * 100 : 0;

            container.BorderTop(1).BorderColor(Colors.Black).PaddingTop(10).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("ОБЩИЕ ИТОГИ ЗА ПЕРИОД").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                });

                row.RelativeItem().AlignRight().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(120);
                        columns.ConstantColumn(80);
                    });

                    table.Cell().Text("Всего план:").SemiBold();
                    table.Cell().AlignRight().Text($"{totalPlan:N0} шт.");

                    table.Cell().Text("Всего выпущено:").SemiBold();
                    table.Cell().AlignRight().Text($"{totalActual:N0} шт.");

                    table.Cell().Text("Всего брак:").SemiBold();
                    table.Cell().AlignRight().Text($"{totalDefect:N0} шт.");

                    table.Cell().Text("Процент брака:").SemiBold().FontColor(Colors.Red.Medium);
                    table.Cell().AlignRight().Text($"{defectRate:N2} %").Bold().FontColor(Colors.Red.Medium);
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text(text =>
            {
                text.Span("Страница ");
                text.CurrentPageNumber();
                text.Span(" из ");
                text.TotalPages();
            });
        }
    }

    internal class DashboardReportDocument : IDocument
    {
        private readonly KpiData _kpi;
        private readonly List<ChartDataPoint> _salesDynamicsData;
        private readonly List<PieChartDataPoint> _topProductsData;
        private readonly byte[]? _salesDynamicsImage;
        private readonly byte[]? _topProductsImage;
        private readonly byte[]? _logoData;

        public DashboardReportDocument(KpiData kpi, List<ChartDataPoint> salesDynamics, List<PieChartDataPoint> topProducts, byte[]? salesDynamicsImage, byte[]? topProductsImage, byte[]? logoData)
        {
            _kpi = kpi;
            _salesDynamicsData = salesDynamics;
            _topProductsData = topProducts;
            _salesDynamicsImage = salesDynamicsImage;
            _topProductsImage = topProductsImage;
            _logoData = logoData;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.DefaultTextStyle(x => x.FontFamily("Calibri"));
                    page.Margin(50);

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(ComposeContent);
                    page.Footer().Element(ComposeFooter);
                });
        }

        private void ComposeHeader(IContainer container)
        {
            var titleStyle = TextStyle.Default.FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Отчет по всей статистике", titleStyle);
                    column.Item().Text(text =>
                    {
                        text.Span("Дата формирования: ").SemiBold();
                        text.Span($"{DateTime.Now:dd.MM.yyyy HH:mm}");
                    });
                    column.Item().Text("Ключевые показатели за 30 дней").FontSize(14);
                });

                row.ConstantItem(100).Column(col =>
                {
                    if (_logoData != null)
                    {
                        col.Item().Image(_logoData).FitArea();
                    }
                    else
                    {
                        col.Item().Text($"ООО \"Комбинат 'СТРОМА'\"");
                    }
                });
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingVertical(40).Column(column =>
            {
                column.Spacing(30);
                column.Item().Element(ComposeKpiCards);
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Динамика продаж по дням (за 30 дней)").FontSize(14).Bold();
                        if (_salesDynamicsImage != null)
                        {
                            col.Item().Image(_salesDynamicsImage);
                        }
                        else
                        {
                            col.Item().Element(ComposeSalesDynamicsTable);
                        }
                    });

                    row.ConstantItem(30);

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Топ-5 продуктов (за все время)").FontSize(14).Bold();
                        if (_topProductsImage != null)
                        {
                            col.Item().Image(_topProductsImage);
                        }
                        else
                        {
                            col.Item().Element(ComposeTopProductsTable);
                        }
                    });
                });
            });
        }

        private void ComposeKpiCards(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Element(KpiCard).AlignCenter().Text($"ОБЩАЯ ВЫРУЧКА\n{_kpi.TotalRevenue30Days:C2}", KpiTextStyle());
                row.ConstantItem(15);
                row.RelativeItem().Element(KpiCard).AlignCenter().Text($"ОБЪЕМ ПРОИЗВОДСТВА\n{_kpi.TotalProduction30Days:N0} шт.", KpiTextStyle());
                row.ConstantItem(15);
                row.RelativeItem().Element(KpiCard).AlignCenter().Text($"СРЕДНИЙ % БРАКА\n{_kpi.AverageDefectRate:N2} %", KpiTextStyle());
                row.ConstantItem(15);
                row.RelativeItem().Element(KpiCard).AlignCenter().Text($"КОЛ-ВО ПРОДАЖ\n{_kpi.SalesCount30Days:N0}", KpiTextStyle());

                static IContainer KpiCard(IContainer c)
                {
                    return c.Border(1).BorderColor(Colors.Grey.Lighten1).Background(Colors.Grey.Lighten5).Padding(10).MinHeight(60).AlignCenter();
                }

                static TextStyle KpiTextStyle()
                {
                    return TextStyle.Default.FontSize(11).SemiBold();
                }
            });
        }

        private void ComposeSalesDynamicsTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                table.Header(header =>
                {
                    header.Cell().Text("Дата");
                    header.Cell().AlignRight().Text("Выручка");
                    header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).Padding(2);
                });

                foreach (var item in _salesDynamicsData)
                {
                    table.Cell().Element(CellStyle).Text($"{item.Date:dd.MM.yyyy}");
                    table.Cell().Element(CellStyle).AlignRight().Text($"{item.Value:C2}");
                }

                static IContainer CellStyle(IContainer container)
                {
                    return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(2);
                }
            });
        }

        private void ComposeTopProductsTable(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                });
                table.Header(header =>
                {
                    header.Cell().Text("Продукт");
                    header.Cell().AlignRight().Text("Выручка");
                    header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).Padding(2);
                });

                foreach (var item in _topProductsData)
                {
                    table.Cell().Element(CellStyle).Text(item.Label);
                    table.Cell().Element(CellStyle).AlignRight().Text($"{item.Value:C2}");
                }

                static IContainer CellStyle(IContainer container)
                {
                    return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(2);
                }
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text(text =>
            {
                text.Span("Страница ");
                text.CurrentPageNumber();
                text.Span(" из ");
                text.TotalPages();
            });
        }
    }
}