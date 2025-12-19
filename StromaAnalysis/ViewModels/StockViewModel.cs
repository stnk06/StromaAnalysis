using StromaAnalysis.Core;
using StromaAnalysis.Services;
using StromaAnalysis.ViewModels;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class StockViewModel : ObservableObject
    {
        public ObservableCollection<ProductionMetricDisplay> AvailableStock { get; }

        public bool IsAdmin { get; }

        public ICommand LoadStockCommand { get; }

        public StockViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();
            AvailableStock = new ObservableCollection<ProductionMetricDisplay>();
            LoadStockCommand = new RelayCommand(ExecuteLoadStock);

            ExecuteLoadStock(null);
        }

        private void ExecuteLoadStock(object? parameter)
        {
            AvailableStock.Clear();
            var data = DataService.GetAvailableBatches();

            foreach (var item in data)
            {
                AvailableStock.Add(item);
            }
        }
    }
}