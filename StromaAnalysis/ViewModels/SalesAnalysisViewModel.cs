using StromaAnalysis.Core;
using System.Collections.ObjectModel;
using StromaAnalysis.Services;
using StromaAnalysis.Models;
using System.Windows.Input;
using System;
using System.Collections.Generic;
using StromaAnalysis.ViewModels;
using System.Linq;
using StromaAnalysis.Views;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;
using System.Globalization;

namespace StromaAnalysis.ViewModels
{
    public class SalesAnalysisViewModel : ObservableObject
    {
        #region --- Свойства (Properties) ---

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set => SetProperty(ref _searchText, value);
        }

        public ObservableCollection<Manager> ManagersFilter { get; }
        public ObservableCollection<Region> RegionsFilter { get; }
        public ObservableCollection<SaleDisplay> Sales { get; }

        private DateTime? _startDate;
        public DateTime? StartDate { get => _startDate; set => SetProperty(ref _startDate, value); }
        private DateTime? _endDate;
        public DateTime? EndDate { get => _endDate; set => SetProperty(ref _endDate, value); }
        private Manager? _selectedManager;
        public Manager? SelectedManager { get => _selectedManager; set => SetProperty(ref _selectedManager, value); }
        private Region? _selectedRegion;
        public Region? SelectedRegion { get => _selectedRegion; set => SetProperty(ref _selectedRegion, value); }

        private SaleDisplay? _selectedSale;
        public SaleDisplay? SelectedSale
        {
            get => _selectedSale;
            set
            {
                SetProperty(ref _selectedSale, value);
            }
        }

        public bool IsAdmin { get; }
        public bool CanModifySales { get; }

        #endregion

        #region --- Свойства Графиков ---

        private SeriesCollection _salesByManagerSeries;
        public SeriesCollection SalesByManagerSeries
        {
            get => _salesByManagerSeries;
            set => SetProperty(ref _salesByManagerSeries, value);
        }

        private SeriesCollection _salesByRegionSeries;
        public SeriesCollection SalesByRegionSeries
        {
            get => _salesByRegionSeries;
            set => SetProperty(ref _salesByRegionSeries, value);
        }

        public Func<ChartPoint, string> PieLabelFormatter { get; }

        #endregion

        #region --- Команды (Commands) ---
        public ICommand ApplyFiltersCommand { get; }
        public ICommand ResetFiltersCommand { get; }

        public ICommand AddSaleCommand { get; }
        public ICommand EditSaleCommand { get; }
        public ICommand DeleteSaleCommand { get; }

        public ICommand ExportCommand { get; }
        public ICommand PrintInvoiceCommand { get; }

        #endregion

        #region --- Конструктор ---

        public SalesAnalysisViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();
            CanModifySales = IsAdmin || UserSessionService.HasRole("Менеджер");

            ManagersFilter = new ObservableCollection<Manager>();
            RegionsFilter = new ObservableCollection<Region>();
            Sales = new ObservableCollection<SaleDisplay>();

            SalesByManagerSeries = new SeriesCollection();
            SalesByRegionSeries = new SeriesCollection();
            PieLabelFormatter = (chartPoint) => $"{chartPoint.Y:C0} ({chartPoint.Participation:P1})";

            ApplyFiltersCommand = new RelayCommand(ExecuteApplyFilters);
            ResetFiltersCommand = new RelayCommand(ExecuteResetFilters);

            AddSaleCommand = new RelayCommand(ExecuteAddSale);
            EditSaleCommand = new RelayCommand(ExecuteEditSale, CanExecuteEditDeletePrint);
            DeleteSaleCommand = new RelayCommand(ExecuteDeleteSale, CanExecuteEditDeletePrint);

            ExportCommand = new RelayCommand(ExecuteExport);
            PrintInvoiceCommand = new RelayCommand(ExecutePrintInvoice, CanExecuteEditDeletePrint);

            LoadFilters();
            ExecuteApplyFilters(null);
        }

        #endregion

        #region --- Логика (Logic) ---

        private void LoadFilters()
        {
            ManagersFilter.Clear();
            var allManagers = new Manager { ManagerID = 0, FullName = "Все менеджеры" };
            ManagersFilter.Add(allManagers);
            var managersFromDb = DataService.GetManagersList();
            foreach (var manager in managersFromDb) ManagersFilter.Add(manager);
            SelectedManager = allManagers;

            RegionsFilter.Clear();
            var allRegions = new Region { RegionID = 0, RegionName = "Все регионы" };
            RegionsFilter.Add(allRegions);
            var regionsFromDb = DataService.GetRegionsList();
            foreach (var region in regionsFromDb) RegionsFilter.Add(region);
            SelectedRegion = allRegions;
        }

        private void ExecuteApplyFilters(object? parameter)
        {
            int? managerId = (SelectedManager?.ManagerID == 0) ? null : SelectedManager?.ManagerID;
            int? regionId = (SelectedRegion?.RegionID == 0) ? null : SelectedRegion?.RegionID;

            Sales.Clear();
            var salesData = DataService.GetSalesDisplay(StartDate, EndDate, managerId, regionId);
            foreach (var sale in salesData) Sales.Add(sale);

            SalesByManagerSeries.Clear();
            var managerData = DataService.GetSalesByManager(StartDate, EndDate, null, managerId, regionId);
            SalesByManagerSeries.AddRange(managerData.Select(d => new PieSeries
            {
                Title = d.Label,
                Values = new ChartValues<decimal> { d.Value },
                DataLabels = true,
                LabelPoint = PieLabelFormatter
            }));

            SalesByRegionSeries.Clear();
            var regionData = DataService.GetSalesByRegion(StartDate, EndDate, null, managerId, regionId);
            SalesByRegionSeries.AddRange(regionData.Select(d => new PieSeries
            {
                Title = d.Label,
                Values = new ChartValues<decimal> { d.Value },
                DataLabels = true,
                LabelPoint = PieLabelFormatter
            }));
        }

        private void ExecuteResetFilters(object? parameter)
        {
            StartDate = null;
            EndDate = null;
            SelectedManager = ManagersFilter.FirstOrDefault(m => m.ManagerID == 0);
            SelectedRegion = RegionsFilter.FirstOrDefault(r => r.RegionID == 0);
            SearchText = string.Empty; // Сброс поиска
            ExecuteApplyFilters(null);
        }

        private void ExecuteAddSale(object? parameter)
        {
            var newSale = new Sale();
            var vm = new SaleEditorViewModel(newSale);
            var editorWindow = new SaleEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                ExecuteApplyFilters(null);
            }
        }

        private void ExecuteEditSale(object? parameter)
        {
            if (SelectedSale == null) return;

            var fullSaleData = DataService.GetFullSaleDetails(SelectedSale.SaleID);

            if (fullSaleData == null)
            {
                MessageBox.Show("Не удалось загрузить данные о продаже для редактирования.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var saleHeader = fullSaleData.SaleHeader;

            var vm = new SaleEditorViewModel(saleHeader);
            var editorWindow = new SaleEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                ExecuteApplyFilters(null);
            }
        }

        private void ExecuteDeleteSale(object? parameter)
        {
            if (SelectedSale == null) return;

            var message = $"Вы уверены, что хотите удалить продажу?\n\nСумма: {SelectedSale.TotalAmount:C2}\nДата: {SelectedSale.SaleDate:dd.MM.yyyy}";
            var dialog = new CustomMessageBox(message, "Подтверждение удаления");
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                bool result = DataService.DeleteSale(SelectedSale.SaleID);
                if (result)
                {
                    ExecuteApplyFilters(null);
                }
            }
        }

        private bool CanExecuteEditDeletePrint(object? parameter)
        {
            return SelectedSale != null;
        }

        private void ExecuteExport(object? parameter)
        {
            ExcelExportService.Export(Sales, "Экспорт_Продаж");
        }

        private void ExecutePrintInvoice(object? parameter)
        {
            if (SelectedSale == null) return;

            try
            {
                var fullSaleData = DataService.GetFullSaleDetails(SelectedSale.SaleID);
                if (fullSaleData == null)
                {
                    MessageBox.Show("Не удалось загрузить полные данные о продаже.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                PdfExportService.GenerateSaleInvoice(
                    fullSaleData.SaleHeader,
                    fullSaleData.Manager,
                    fullSaleData.Region,
                    fullSaleData.Items);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подготовке к печати PDF: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}