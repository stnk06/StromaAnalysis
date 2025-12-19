using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using StromaAnalysis.Views;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using LiveCharts;
using LiveCharts.Wpf;
using LiveCharts.Defaults;
using System.Windows.Media;

namespace StromaAnalysis.ViewModels
{
    public class ProductionViewModel : ObservableObject
    {
        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set => SetProperty(ref _searchText, value);
        }

        public ObservableCollection<Product> ProductsFilter { get; }
        public ObservableCollection<ProductionMetricDisplay> Metrics { get; }

        private DateTime? _startDate;
        public DateTime? StartDate { get => _startDate; set => SetProperty(ref _startDate, value); }

        private DateTime? _endDate;
        public DateTime? EndDate { get => _endDate; set => SetProperty(ref _endDate, value); }

        private Product? _selectedProduct;
        public Product? SelectedProduct { get => _selectedProduct; set => SetProperty(ref _selectedProduct, value); }

        private ProductionMetricDisplay? _selectedMetric;
        public ProductionMetricDisplay? SelectedMetric
        {
            get => _selectedMetric;
            set
            {
                SetProperty(ref _selectedMetric, value);
            }
        }

        private SeriesCollection _productionByProductSeries;
        public SeriesCollection ProductionByProductSeries
        {
            get => _productionByProductSeries;
            set => SetProperty(ref _productionByProductSeries, value);
        }

        private string[] _productionByProductLabels;
        public string[] ProductionByProductLabels
        {
            get => _productionByProductLabels;
            set => SetProperty(ref _productionByProductLabels, value);
        }

        private SeriesCollection _productionDynamicsSeries;
        public SeriesCollection ProductionDynamicsSeries
        {
            get => _productionDynamicsSeries;
            set => SetProperty(ref _productionDynamicsSeries, value);
        }

        public Func<double, string> YAxisFormatter { get; }
        public Func<double, string> XAxisFormatter { get; }

        public ICommand ApplyFiltersCommand { get; }
        public ICommand ResetFiltersCommand { get; }
        public ICommand AddMetricCommand { get; }
        public ICommand EditMetricCommand { get; }
        public ICommand DeleteMetricCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand PrintReportCommand { get; }

        public bool IsAdmin { get; }
        public bool CanModifyProduction { get; }

        public ProductionViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();
            CanModifyProduction = IsAdmin || UserSessionService.HasRole("Работник производства");

            ProductsFilter = new ObservableCollection<Product>();
            Metrics = new ObservableCollection<ProductionMetricDisplay>();

            ProductionByProductSeries = new SeriesCollection();
            _productionByProductLabels = Array.Empty<string>();
            ProductionDynamicsSeries = new SeriesCollection();

            YAxisFormatter = (value) => value.ToString("N0");
            XAxisFormatter = (value) => new DateTime((long)value).ToString("dd.MM");

            ApplyFiltersCommand = new RelayCommand(ExecuteApplyFilters);
            ResetFiltersCommand = new RelayCommand(ExecuteResetFilters);
            AddMetricCommand = new RelayCommand(ExecuteAddMetric);
            EditMetricCommand = new RelayCommand(ExecuteEditMetric, CanExecuteEditDelete);
            DeleteMetricCommand = new RelayCommand(ExecuteDeleteMetric, CanExecuteEditDelete);
            ExportCommand = new RelayCommand(ExecuteExport);
            PrintReportCommand = new RelayCommand(ExecutePrintReport);

            LoadFilters();
            ExecuteApplyFilters(null);
        }

        private void LoadFilters()
        {
            ProductsFilter.Clear();
            var allProducts = new Product { ProductID = 0, ProductName = "Все продукты" };
            ProductsFilter.Add(allProducts);
            var productsFromDb = DataService.GetProductsList();
            foreach (var product in productsFromDb) ProductsFilter.Add(product);
            SelectedProduct = allProducts;
        }

        private void ExecuteApplyFilters(object? parameter)
        {
            int? productId = (SelectedProduct?.ProductID == 0) ? null : SelectedProduct?.ProductID;

            Metrics.Clear();
            var metricsData = DataService.GetProductionMetricsDisplay(StartDate, EndDate, productId);
            foreach (var metric in metricsData) Metrics.Add(metric);


            ProductionByProductSeries.Clear();
            var productData = DataService.GetProductionByProduct(StartDate, EndDate, productId);

            productData.Reverse();

            ProductionByProductSeries.Add(new RowSeries
            {
                Title = "Факт выпуска",
                Values = new ChartValues<decimal>(productData.Select(d => d.Value)),
                DataLabels = true,
                LabelPoint = chartPoint => chartPoint.X.ToString("N0")
            });
            ProductionByProductLabels = productData.Select(d => d.Label).ToArray();
            OnPropertyChanged(nameof(ProductionByProductLabels));


            ProductionDynamicsSeries.Clear();
            var dynamicsData = DataService.GetProductionDynamics(StartDate, EndDate, productId);
            ProductionDynamicsSeries.Add(new LineSeries
            {
                Title = "Факт (шт.)",
                Values = new ChartValues<DateTimePoint>(dynamicsData.Select(d => new DateTimePoint(d.Date, (double)d.Value))),
                PointGeometry = DefaultGeometries.Circle,
                PointGeometrySize = 10,
                Stroke = new SolidColorBrush(Color.FromRgb(0, 140, 255)),
                Fill = Brushes.Transparent
            });
        }

        private void ExecuteResetFilters(object? parameter)
        {
            StartDate = null;
            EndDate = null;
            SelectedProduct = ProductsFilter.FirstOrDefault(p => p.ProductID == 0);
            SearchText = string.Empty;
            ExecuteApplyFilters(null);
        }

        private void ExecuteAddMetric(object? parameter)
        {
            var newMetric = new ProductionMetric
            {
                MetricDate = DateTime.Now
            };

            var vm = new ProductionEditorViewModel(newMetric);
            var editorWindow = new ProductionEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                ExecuteApplyFilters(null);
            }
        }

        private void ExecuteEditMetric(object? parameter)
        {
            if (SelectedMetric == null) return;

            var vm = new ProductionEditorViewModel(SelectedMetric);
            var editorWindow = new ProductionEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                ExecuteApplyFilters(null);
            }
        }

        private void ExecuteDeleteMetric(object? parameter)
        {
            if (SelectedMetric == null) return;

            var message = $"Вы уверены, что хотите удалить запись (ID: {SelectedMetric.MetricID})?\n\nПродукт: {SelectedMetric.ProductName}\nДата: {SelectedMetric.MetricDate:dd.MM.yyyy}";
            var dialog = new CustomMessageBox(message, "Подтверждение удаления");
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                bool result = DataService.DeleteProductionMetric(SelectedMetric.MetricID);
                if (result)
                {
                    ExecuteApplyFilters(null);
                }
            }
        }

        private bool CanExecuteEditDelete(object? parameter)
        {
            return SelectedMetric != null;
        }

        private void ExecuteExport(object? parameter)
        {
            ExcelExportService.Export(Metrics, "Экспорт_Производства");
        }

        private void ExecutePrintReport(object? parameter)
        {
            var settingsVm = new ProductionReportSettingsViewModel();
            var settingsWindow = new ProductionReportSettingsWindow
            {
                DataContext = settingsVm,
                Owner = Application.Current.MainWindow
            };

            if (settingsWindow.ShowDialog() == true)
            {
                try
                {
                    var startDate = settingsVm.StartDate.GetValueOrDefault();
                    var endDate = settingsVm.EndDate.GetValueOrDefault();

                    var metricsData = DataService.GetProductionMetricsDisplay(startDate, endDate, null);

                    if (!metricsData.Any())
                    {
                        MessageBox.Show("За выбранный период нет данных для отчета.", "Пустой отчет", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    PdfExportService.GenerateProductionReport(startDate, endDate, metricsData);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при подготовке отчета: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}