using StromaAnalysis.Core;
using StromaAnalysis.Services;
using StromaAnalysis.Views;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private object? _currentViewModel;
        public object? CurrentViewModel
        {
            get => _currentViewModel;
            private set => SetProperty(ref _currentViewModel, value);
        }

        public ICommand ShowDashboardViewCommand { get; }
        public ICommand ShowSalesViewCommand { get; }
        public ICommand ShowProductionViewCommand { get; }
        public ICommand ShowDictionariesViewCommand { get; }
        public ICommand ShowCostsViewCommand { get; }
        public ICommand ShowStockViewCommand { get; }
        public ICommand ShowHelpCommand { get; }

        public bool IsAdmin { get; }

        private DashboardViewModel? _dashboardViewModel;
        private SalesAnalysisViewModel? _salesAnalysisViewModel;
        private ProductionViewModel? _productionViewModel;
        private DictionariesViewModel? _dictionariesViewModel;
        private CostsViewModel? _costsViewModel;
        private StockViewModel? _stockViewModel;

        public MainViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();

            ShowDashboardViewCommand = new RelayCommand(ExecuteShowDashboardView);
            ShowSalesViewCommand = new RelayCommand(ExecuteShowSalesView);
            ShowProductionViewCommand = new RelayCommand(ExecuteShowProductionView);
            ShowDictionariesViewCommand = new RelayCommand(ExecuteShowDictionariesView);
            ShowCostsViewCommand = new RelayCommand(ExecuteShowCostsView);
            ShowStockViewCommand = new RelayCommand(ExecuteShowStockView);

            ShowHelpCommand = new RelayCommand(ExecuteShowHelp);
        }

        public void LoadDefaultView()
        {
            ExecuteShowDashboardView(null);
        }

        private void ExecuteShowDashboardView(object? parameter)
        {
            _dashboardViewModel ??= new DashboardViewModel();
            CurrentViewModel = _dashboardViewModel;
        }

        private void ExecuteShowSalesView(object? parameter)
        {
            _salesAnalysisViewModel ??= new SalesAnalysisViewModel();
            CurrentViewModel = _salesAnalysisViewModel;
        }

        private void ExecuteShowProductionView(object? parameter)
        {
            _productionViewModel ??= new ProductionViewModel();
            CurrentViewModel = _productionViewModel;
        }

        private void ExecuteShowDictionariesView(object? parameter)
        {
            _dictionariesViewModel ??= new DictionariesViewModel();
            CurrentViewModel = _dictionariesViewModel;
        }

        private void ExecuteShowCostsView(object? parameter)
        {
            _costsViewModel ??= new CostsViewModel();
            CurrentViewModel = _costsViewModel;
        }

        private void ExecuteShowStockView(object? parameter)
        {
            _stockViewModel ??= new StockViewModel();
            CurrentViewModel = _stockViewModel;
        }

        private void ExecuteShowHelp(object? parameter)
        {
            var helpWindow = new HelpWindow();

            if (Application.Current.MainWindow != null)
            {
                helpWindow.Owner = Application.Current.MainWindow;
            }

            helpWindow.ShowDialog();
        }
    }
}