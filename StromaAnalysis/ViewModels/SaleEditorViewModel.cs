using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class SaleEditorViewModel : ValidatableViewModel
    {
        #region Свойства Заказа
        private Sale _currentSale;
        public Sale CurrentSale
        {
            get => _currentSale;
            set => SetProperty(ref _currentSale, value);
        }

        public string WindowTitle { get; }
        public ObservableCollection<Manager> Managers { get; }
        public ObservableCollection<Region> Regions { get; }
        public ObservableCollection<ProductionMetricDisplay> AvailableBatches { get; }

        private Manager? _selectedManager;
        public Manager? SelectedManager
        {
            get => _selectedManager;
            set
            {
                if (SetProperty(ref _selectedManager, value))
                {
                    Validate();
                }
            }
        }

        private Region? _selectedRegion;
        public Region? SelectedRegion
        {
            get => _selectedRegion;
            set
            {
                if (SetProperty(ref _selectedRegion, value))
                {
                    Validate();
                }
            }
        }

        private DateTime? _saleDateNullable;
        public DateTime? SaleDateNullable
        {
            get => _saleDateNullable;
            set
            {
                if (SetProperty(ref _saleDateNullable, value))
                {
                    Validate();
                }
            }
        }

        private User? CurrentUser { get; }
        public ObservableCollection<SelectableRoleViewModel> Roles { get; }
        #endregion

        #region --- Свойства Позиций (Детали) ---
        public ObservableCollection<SaleItemDisplay> ItemsInCart { get; }

        private SaleItemDisplay? _selectedItemInCart;
        public SaleItemDisplay? SelectedItemInCart
        {
            get => _selectedItemInCart;
            set => SetProperty(ref _selectedItemInCart, value);
        }

        private ProductionMetricDisplay? _selectedBatchToAdd;
        public ProductionMetricDisplay? SelectedBatchToAdd
        {
            get => _selectedBatchToAdd;
            set => SetProperty(ref _selectedBatchToAdd, value);
        }

        private string _quantityToAddString = "1";
        public string QuantityToAddString
        {
            get => _quantityToAddString;
            set => SetProperty(ref _quantityToAddString, value);
        }

        private string _pricePerItemString = "0";
        public string PricePerItemString
        {
            get => _pricePerItemString;
            set
            {
                if (SetProperty(ref _pricePerItemString, value) && SelectedBatchToAdd != null)
                {
                }
            }
        }

        private decimal _totalAmount;
        public decimal TotalAmount
        {
            get => _totalAmount;
            set => SetProperty(ref _totalAmount, value);
        }
        #endregion

        #region --- Команды ---
        public ICommand AddItemToCartCommand { get; }
        public ICommand RemoveItemFromCartCommand { get; }
        public ICommand BatchSelectionChangedCommand { get; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }
        #endregion

        private bool _isNew;

        public SaleEditorViewModel(Sale sale)
        {
            _currentSale = sale;
            _isNew = sale.SaleID == 0;
            WindowTitle = _isNew ? "Новая продажа" : $"Редактировать продажу (ID: {sale.SaleID})";

            Managers = new ObservableCollection<Manager>();
            Regions = new ObservableCollection<Region>();
            AvailableBatches = new ObservableCollection<ProductionMetricDisplay>();
            ItemsInCart = new ObservableCollection<SaleItemDisplay>();
            Roles = new ObservableCollection<SelectableRoleViewModel>();

            CurrentUser = UserSessionService.CurrentUser;
            _saleDateNullable = _isNew ? DateTime.Today : sale.SaleDate;

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            AddItemToCartCommand = new RelayCommand(ExecuteAddItemToCart, CanExecuteAddItem);
            RemoveItemFromCartCommand = new RelayCommand(ExecuteRemoveItemFromCart, CanExecuteRemoveItem);
            BatchSelectionChangedCommand = new RelayCommand(ExecuteBatchSelectionChanged);

            ItemsInCart.CollectionChanged += (s, e) => CalculateTotal();

            LoadInitialData();
            Validate();
        }

        private void LoadInitialData()
        {
            var managersFromDb = DataService.GetManagersList();
            Managers.Clear();
            foreach (var m in managersFromDb) Managers.Add(m);

            var regionsFromDb = DataService.GetRegionsList();
            Regions.Clear();
            foreach (var r in regionsFromDb) Regions.Add(r);

            if (!_isNew)
            {
                SelectedManager = Managers.FirstOrDefault(m => m.ManagerID == _currentSale.ManagerID);
                SelectedRegion = Regions.FirstOrDefault(r => r.RegionID == _currentSale.RegionID);
            }

            LoadBatchesAndItems();

            var allRoles = DataService.GetRoles();
            var userRoleIds = CurrentUser != null ? DataService.GetUserRoleIds(CurrentUser.UserID) : new List<int>();
            Roles.Clear();
            foreach (var role in allRoles)
            {
                var selectableRole = new SelectableRoleViewModel(role)
                {
                    IsSelected = userRoleIds.Contains(role.RoleID)
                };
                Roles.Add(selectableRole);
            }
        }

        private void LoadBatchesAndItems()
        {
            AvailableBatches.Clear();
            var batchesFromDb = DataService.GetAvailableBatchesForSale(CurrentSale.SaleID);

            if (!_isNew)
            {
                var currentItems = DataService.GetSaleItemsForSale(_currentSale.SaleID);
                foreach (var item in currentItems)
                {
                    var batchData = batchesFromDb.FirstOrDefault(b => b.MetricID == item.MetricID);
                    if (batchData != null)
                    {
                        item.AvailableStock = batchData.AvailableStock + item.Quantity;
                    }
                    ItemsInCart.Add(item);
                }
            }

            foreach (var b in batchesFromDb)
            {
                AvailableBatches.Add(b);
            }

            CalculateTotal();
            Validate();
        }

        private void CalculateTotal()
        {
            TotalAmount = ItemsInCart.Sum(item => item.TotalAmount);
            OnPropertyChanged(nameof(TotalAmount));
        }

        #region --- Логика Корзины ---
        private void ExecuteBatchSelectionChanged(object? parameter)
        {
            if (SelectedBatchToAdd != null)
            {
                PricePerItemString = SelectedBatchToAdd.ListPrice.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                PricePerItemString = "0";
            }
        }

        private bool CanExecuteAddItem(object? parameter)
        {
            return SelectedBatchToAdd != null;
        }

        private void ExecuteAddItemToCart(object? parameter)
        {
            if (SelectedBatchToAdd == null)
            {
                ShowError("Выберите партию продукции.");
                return;
            }

            if (!decimal.TryParse(QuantityToAddString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal requestedQty))
            {
                ShowError("Количество: Введите корректное число (без букв).");
                return;
            }

            if (requestedQty <= 0)
            {
                ShowError("Количество должно быть больше 0.");
                return;
            }

            if (!decimal.TryParse(PricePerItemString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal inputPrice))
            {
                ShowError("Цена: Введите корректное число (без букв).");
                return;
            }

            if (inputPrice <= 0)
            {
                ShowError("Цена должна быть больше 0.");
                return;
            }

            if (inputPrice < SelectedBatchToAdd.ListPrice)
            {
                ShowError($"Цена продажи ({inputPrice:C2}) не может быть ниже прайсовой ({SelectedBatchToAdd.ListPrice:C2}).");
                return;
            }

            var currentBatch = AvailableBatches.FirstOrDefault(b => b.MetricID == SelectedBatchToAdd.MetricID);
            if (currentBatch == null) return;

            var itemInCart = ItemsInCart.FirstOrDefault(i => i.MetricID == currentBatch.MetricID);
            decimal qtyInCart = itemInCart?.Quantity ?? 0;
            decimal actualAvailableStock = currentBatch.AvailableStock + qtyInCart;

            if (requestedQty > actualAvailableStock)
            {
                ShowError($"Недостаточно на складе. Доступно: {actualAvailableStock:N2} шт.");
                return;
            }

            if (itemInCart != null)
            {
                currentBatch.AvailableStock += itemInCart.Quantity;
                itemInCart.Quantity = requestedQty;
                itemInCart.UnitPrice = inputPrice;
            }
            else
            {
                ItemsInCart.Add(new SaleItemDisplay
                {
                    MetricID = currentBatch.MetricID,
                    SaleID = CurrentSale.SaleID,
                    ProductName = currentBatch.ProductName,
                    BatchDate = currentBatch.MetricDate,
                    Quantity = requestedQty,
                    UnitPrice = inputPrice,
                    AvailableStock = currentBatch.AvailableStock
                });
            }

            currentBatch.AvailableStock -= requestedQty;
            currentBatch.AvailableStock = Math.Max(0, currentBatch.AvailableStock);

            SelectedBatchToAdd = null;
            QuantityToAddString = "1";
            PricePerItemString = "0";

            CalculateTotal();
            Validate();
        }

        private bool CanExecuteRemoveItem(object? parameter)
        {
            return SelectedItemInCart != null;
        }

        private void ExecuteRemoveItemFromCart(object? parameter)
        {
            if (SelectedItemInCart != null)
            {
                var batchToRestore = AvailableBatches.FirstOrDefault(b => b.MetricID == SelectedItemInCart.MetricID);
                if (batchToRestore != null)
                {
                    batchToRestore.AvailableStock += SelectedItemInCart.Quantity;
                }

                ItemsInCart.Remove(SelectedItemInCart);
                CalculateTotal();
                Validate();
            }
        }
        #endregion

        private bool CanExecuteSave(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteSave(object? parameter)
        {
            if (!Validate()) return;

            CurrentSale.ManagerID = SelectedManager!.ManagerID;
            CurrentSale.RegionID = SelectedRegion!.RegionID;
            CurrentSale.SaleDate = SaleDateNullable!.Value;
            CurrentSale.TotalAmount = TotalAmount;

            var itemsToSave = ItemsInCart.Select(item => new SaleItem
            {
                SaleItemID = item.SaleItemID,
                SaleID = item.SaleID,
                MetricID = item.MetricID,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            }).ToList();

            if (!_isNew && CurrentUser != null && CurrentUser.Login.ToLower() == "admin")
            {
                var adminRole = Roles.FirstOrDefault(r => r.RoleName == "Администратор");
                if (adminRole != null && !adminRole.IsSelected && DataService.IsLastAdmin(CurrentUser.UserID))
                {
                    ShowError("Нельзя снять роль 'Администратор', если это единственный активный администратор в системе.");
                    return;
                }
            }

            bool success = DataService.SaveSaleTransaction(CurrentSale, itemsToSave);

            if (success)
            {
                CloseAction?.Invoke(true);
            }
            else
            {
                AddError(nameof(SaveCommand), "Ошибка сохранения транзакции в БД.");
            }
        }

        private void ExecuteCancel(object? parameter)
        {
            CloseAction?.Invoke(false);
        }

        public override bool Validate()
        {
            ClearAllErrors();

            if (SaleDateNullable == null)
            {
                AddError(nameof(SaleDateNullable), "Дата продажи не может быть пустой.");
            }
            else if (SaleDateNullable.Value.Date > DateTime.Now.Date)
            {
                AddError(nameof(SaleDateNullable), "Дата продажи не может быть в будущем.");
            }

            if (SelectedManager == null)
            {
                AddError(nameof(SelectedManager), "Менеджер должен быть выбран.");
            }

            if (SelectedRegion == null)
            {
                AddError(nameof(SelectedRegion), "Регион должен быть выбран.");
            }

            if (!ItemsInCart.Any())
            {
                AddError("Cart", "Корзина не может быть пустой.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}