using LiveCharts;
using LiveCharts.Defaults;
using LiveCharts.Wpf;
using StromaAnalysis.Core;
using StromaAnalysis.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace StromaAnalysis.ViewModels
{
    public class DashboardViewModel : ObservableObject
    {
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private bool _isContentLoaded;
        public bool IsContentLoaded
        {
            get => _isContentLoaded;
            set => SetProperty(ref _isContentLoaded, value);
        }

        private KpiData _kpiData;
        public KpiData KpiData
        {
            get => _kpiData;
            set => SetProperty(ref _kpiData, value);
        }

        private SeriesCollection _salesDynamicsSeries;
        public SeriesCollection SalesDynamicsSeries
        {
            get => _salesDynamicsSeries;
            set => SetProperty(ref _salesDynamicsSeries, value);
        }

        private SeriesCollection _topProductsSeries;
        public SeriesCollection TopProductsSeries
        {
            get => _topProductsSeries;
            set => SetProperty(ref _topProductsSeries, value);
        }

        public Func<ChartPoint, string> PieLabelFormatter { get; }
        public Func<double, string> YAxisFormatter { get; }
        public Func<double, string> XAxisFormatter { get; }

        public ICommand RefreshCommand { get; }

        public List<ChartDataPoint> SalesDynamicsData { get; private set; }
        public List<PieChartDataPoint> TopProductsData { get; private set; }

        public DashboardViewModel()
        {
            _kpiData = new KpiData();
            _salesDynamicsSeries = new SeriesCollection();
            _topProductsSeries = new SeriesCollection();
            SalesDynamicsData = new List<ChartDataPoint>();
            TopProductsData = new List<PieChartDataPoint>();

            PieLabelFormatter = (chartPoint) =>
            {
                return $"{chartPoint.Y:C0} ({chartPoint.Participation:P1})";
            };

            YAxisFormatter = (value) => value.ToString("C0");
            XAxisFormatter = (value) => new DateTime((long)value).ToString("dd.MM");

            RefreshCommand = new RelayCommand(async (_) => await LoadDashboardData());

            _ = LoadDashboardData();
        }

        private async Task LoadDashboardData()
        {
            try
            {
                IsLoading = true;
                IsContentLoaded = false;

                KpiData loadedKpi = await Task.Run(() => DataService.GetDashboardKpiData());
                List<ChartDataPoint> salesData = await Task.Run(() => DataService.GetSalesDynamics());
                List<PieChartDataPoint> topProductsData = await Task.Run(() => DataService.GetTop5Products());

                Application.Current.Dispatcher.Invoke(() =>
                {
                    KpiData = loadedKpi;
                    SalesDynamicsData = salesData;
                    TopProductsData = topProductsData;

                    SalesDynamicsSeries.Clear();
                    SalesDynamicsSeries.Add(new LineSeries
                    {
                        Title = "Выручка",
                        Values = new ChartValues<DateTimePoint>(salesData.Select(d => new DateTimePoint(d.Date, (double)d.Value))),
                        PointGeometry = DefaultGeometries.Circle,
                        PointGeometrySize = 10,
                        Stroke = new SolidColorBrush(Color.FromRgb(0, 140, 255)),
                        Fill = new SolidColorBrush(Color.FromRgb(0, 140, 255)) { Opacity = 0.2 }
                    });

                    TopProductsSeries.Clear();
                    TopProductsSeries.AddRange(topProductsData.Select(tp => new PieSeries
                    {
                        Title = tp.Label,
                        Values = new ChartValues<decimal> { tp.Value },
                        DataLabels = true,
                        LabelPoint = PieLabelFormatter
                    }));
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Критическая ошибка загрузки дашборда: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    IsLoading = false;
                    IsContentLoaded = true;
                });
            }
        }
    }
}