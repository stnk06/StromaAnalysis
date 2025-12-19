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
    public class ProductEditorViewModel : ValidatableViewModel
    {
        private Product _currentProduct;
        public Product CurrentProduct
        {
            get => _currentProduct;
            set => SetProperty(ref _currentProduct, value);
        }

        public string WindowTitle { get; }
        public ObservableCollection<ProductCategory> Categories { get; }

        private ProductCategory? _selectedCategory;
        public ProductCategory? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    Validate();
                }
            }
        }

        private string _costPriceString;
        public string CostPriceString
        {
            get => _costPriceString;
            set
            {
                if (SetProperty(ref _costPriceString, value))
                {
                    Validate();
                }
            }
        }

        private string _listPriceString;
        public string ListPriceString
        {
            get => _listPriceString;
            set
            {
                if (SetProperty(ref _listPriceString, value))
                {
                    Validate();
                }
            }
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        private bool _isNew;

        public ProductEditorViewModel(Product product)
        {
            _currentProduct = product;
            _isNew = product.ProductID == 0;
            WindowTitle = _isNew ? "Добавить продукт" : $"Редактировать продукт (ID: {product.ProductID})";
            Categories = new ObservableCollection<ProductCategory>();
            _costPriceString = product.CostPrice.ToString(CultureInfo.InvariantCulture);
            _listPriceString = product.ListPrice.ToString(CultureInfo.InvariantCulture);

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            LoadComboBoxes();
            Validate();
        }

        private void LoadComboBoxes()
        {
            var categoriesFromDb = DataService.GetCategories();
            Categories.Clear();
            foreach (var c in categoriesFromDb)
            {
                Categories.Add(c);
            }

            if (!_isNew && CurrentProduct.CategoryID.HasValue)
            {
                SelectedCategory = Categories.FirstOrDefault(c => c.CategoryID == CurrentProduct.CategoryID.Value);
            }
        }

        private bool CanExecuteSave(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteSave(object? parameter)
        {
            if (!Validate()) return;

            CurrentProduct.CategoryID = SelectedCategory?.CategoryID;
            CurrentProduct.CostPrice = decimal.Parse(_costPriceString, CultureInfo.InvariantCulture);
            CurrentProduct.ListPrice = decimal.Parse(_listPriceString, CultureInfo.InvariantCulture);

            bool success;
            if (_isNew)
            {
                success = DataService.AddProduct(CurrentProduct);
            }
            else
            {
                success = DataService.UpdateProduct(CurrentProduct);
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

            if (string.IsNullOrWhiteSpace(CurrentProduct.ProductName))
            {
                AddError(nameof(CurrentProduct.ProductName), "Название продукта не может быть пустым.");
            }
            else if (CurrentProduct.ProductName.Length > 250)
            {
                AddError(nameof(CurrentProduct.ProductName), "Название не должно превышать 250 символов.");
            }

            if (CurrentProduct.SKU != null && CurrentProduct.SKU.Length > 100)
            {
                AddError(nameof(CurrentProduct.SKU), "Артикул не должен превышать 100 символов.");
            }

            if (string.IsNullOrWhiteSpace(CostPriceString))
            {
                AddError(nameof(CostPriceString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(CostPriceString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cost))
            {
                AddError(nameof(CostPriceString), "Ошибка: Вводите только цифры (без букв).");
            }
            else if (cost <= 0)
            {
                AddError(nameof(CostPriceString), "Себестоимость должна быть больше 0.");
            }

            if (string.IsNullOrWhiteSpace(ListPriceString))
            {
                AddError(nameof(ListPriceString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(ListPriceString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
            {
                AddError(nameof(ListPriceString), "Ошибка: Вводите только цифры (без букв).");
            }
            else if (price <= 0)
            {
                AddError(nameof(ListPriceString), "Цена должна быть больше 0.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}