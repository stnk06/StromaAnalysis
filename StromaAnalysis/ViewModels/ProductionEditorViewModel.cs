using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class ProductionEditorViewModel : ValidatableViewModel
    {
        private ProductionMetric _currentMetric;
        public ProductionMetric CurrentMetric
        {
            get => _currentMetric;
            set => SetProperty(ref _currentMetric, value);
        }

        public string WindowTitle { get; }
        public ObservableCollection<Product> Products { get; }

        private Product? _selectedProduct;
        public Product? SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                if (SetProperty(ref _selectedProduct, value))
                {
                    Validate();
                }
            }
        }

        private string _planAmountString;
        public string PlanAmountString
        {
            get => _planAmountString;
            set
            {
                if (SetProperty(ref _planAmountString, value))
                {
                    CalculateDefect();
                    Validate();
                }
            }
        }

        private string _actualAmountString;
        public string ActualAmountString
        {
            get => _actualAmountString;
            set
            {
                if (SetProperty(ref _actualAmountString, value))
                {
                    CalculateDefect();
                    Validate();
                }
            }
        }

        private string _defectAmountString;
        public string DefectAmountString
        {
            get => _defectAmountString;
            set
            {
                if (SetProperty(ref _defectAmountString, value))
                {
                    Validate();
                }
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        private bool _isNew;

        public ProductionEditorViewModel(ProductionMetric metric)
        {
            _currentMetric = metric;
            _isNew = metric.MetricID == 0;
            WindowTitle = _isNew ? "Добавить показатель производства" : $"Редактировать показатель (ID: {metric.MetricID})";
            Products = new ObservableCollection<Product>();
            _planAmountString = metric.PlanAmount.ToString(CultureInfo.InvariantCulture);
            _actualAmountString = metric.ActualAmount.ToString(CultureInfo.InvariantCulture);
            _defectAmountString = metric.DefectAmount.ToString(CultureInfo.InvariantCulture);

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            LoadComboBoxes();
            Validate();
        }

        private void CalculateDefect()
        {
            if (decimal.TryParse(PlanAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal plan) &&
                decimal.TryParse(ActualAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal actual))
            {
                decimal defect = plan - actual;
                if (defect < 0) defect = 0;
                DefectAmountString = defect.ToString("N2", CultureInfo.InvariantCulture);
            }
        }

        private void LoadComboBoxes()
        {
            var productsFromDb = DataService.GetProductsList();
            Products.Clear();
            foreach (var p in productsFromDb)
            {
                Products.Add(p);
            }

            if (!_isNew)
            {
                SelectedProduct = Products.FirstOrDefault(p => p.ProductID == CurrentMetric.ProductID);
            }
        }

        private bool CanExecuteSave(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteSave(object? parameter)
        {
            if (!Validate()) return;

            CurrentMetric.ProductID = SelectedProduct!.ProductID;
            CurrentMetric.PlanAmount = decimal.Parse(_planAmountString, CultureInfo.InvariantCulture);
            CurrentMetric.ActualAmount = decimal.Parse(_actualAmountString, CultureInfo.InvariantCulture);
            CurrentMetric.DefectAmount = decimal.Parse(_defectAmountString, CultureInfo.InvariantCulture);

            bool success;
            if (_isNew)
            {
                success = DataService.AddProductionMetric(CurrentMetric);
            }
            else
            {
                success = DataService.UpdateProductionMetric(CurrentMetric);
            }

            if (success)
            {
                CloseAction?.Invoke(true);
            }
            else
            {
                AddError(nameof(SaveCommand), "Ошибка сохранения данных в БД.");
            }
        }

        private void ExecuteCancel(object? parameter)
        {
            CloseAction?.Invoke(false);
        }

        public override bool Validate()
        {
            ClearAllErrors();

            if (SelectedProduct == null)
            {
                AddError(nameof(SelectedProduct), "Продукт должен быть выбран.");
            }

            if (string.IsNullOrWhiteSpace(PlanAmountString))
            {
                AddError(nameof(PlanAmountString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(PlanAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal plan))
            {
                AddError(nameof(PlanAmountString), "Ошибка: Вводите только цифры.");
            }
            else if (plan <= 0)
            {
                AddError(nameof(PlanAmountString), "План должен быть больше 0.");
            }

            if (string.IsNullOrWhiteSpace(ActualAmountString))
            {
                AddError(nameof(ActualAmountString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(ActualAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal actual))
            {
                AddError(nameof(ActualAmountString), "Ошибка: Вводите только цифры.");
            }
            else if (actual < 0)
            {
                AddError(nameof(ActualAmountString), "Факт не может быть отрицательным.");
            }

            if (!decimal.TryParse(DefectAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal defect))
            {
                AddError(nameof(DefectAmountString), "Ошибка вычисления брака.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}