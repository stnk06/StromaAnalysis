using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using StromaAnalysis.ViewModels;
using StromaAnalysis.Views;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class DictionariesViewModel : ObservableObject
    {
        private string _searchProductText = string.Empty;
        public string SearchProductText
        {
            get => _searchProductText;
            set => SetProperty(ref _searchProductText, value);
        }

        #region Коллекции

        public ObservableCollection<ProductDisplay> Products { get; }
        public ObservableCollection<ProductCategory> Categories { get; }
        public ObservableCollection<Manager> Managers { get; }
        public ObservableCollection<Region> Regions { get; }
        public ObservableCollection<User> Users { get; }

        #endregion

        #region Выбранные элементы

        private ProductDisplay? _selectedProduct;
        public ProductDisplay? SelectedProduct
        {
            get => _selectedProduct;
            set => SetProperty(ref _selectedProduct, value);
        }

        private ProductCategory? _selectedCategory;
        public ProductCategory? SelectedCategory
        {
            get => _selectedCategory;
            set => SetProperty(ref _selectedCategory, value);
        }

        private Manager? _selectedManager;
        public Manager? SelectedManager
        {
            get => _selectedManager;
            set => SetProperty(ref _selectedManager, value);
        }

        private Region? _selectedRegion;
        public Region? SelectedRegion
        {
            get => _selectedRegion;
            set => SetProperty(ref _selectedRegion, value);
        }

        private User? _selectedUser;
        public User? SelectedUser
        {
            get => _selectedUser;
            set => SetProperty(ref _selectedUser, value);
        }

        #endregion

        #region Команды (CRUD)

        public ICommand AddProductCommand { get; }
        public ICommand EditProductCommand { get; }
        public ICommand DeleteProductCommand { get; }
        public ICommand ExportProductsCommand { get; }

        public ICommand AddCategoryCommand { get; }
        public ICommand EditCategoryCommand { get; }
        public ICommand DeleteCategoryCommand { get; }

        public ICommand AddManagerCommand { get; }
        public ICommand EditManagerCommand { get; }
        public ICommand DeleteManagerCommand { get; }

        public ICommand AddRegionCommand { get; }
        public ICommand EditRegionCommand { get; }
        public ICommand DeleteRegionCommand { get; }

        public ICommand AddUserCommand { get; }
        public ICommand EditUserCommand { get; }
        public ICommand DeleteUserCommand { get; }

        #endregion

        public bool IsAdmin { get; }

        public DictionariesViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();

            Products = new ObservableCollection<ProductDisplay>();
            Categories = new ObservableCollection<ProductCategory>();
            Managers = new ObservableCollection<Manager>();
            Regions = new ObservableCollection<Region>();
            Users = new ObservableCollection<User>();

            AddProductCommand = new RelayCommand(ExecuteAddProduct);
            EditProductCommand = new RelayCommand(ExecuteEditProduct, (p) => SelectedProduct != null);
            DeleteProductCommand = new RelayCommand(ExecuteDeleteProduct, (p) => SelectedProduct != null);
            ExportProductsCommand = new RelayCommand(ExecuteExportProducts);

            AddCategoryCommand = new RelayCommand(ExecuteAddCategory);
            EditCategoryCommand = new RelayCommand(ExecuteEditCategory, (p) => SelectedCategory != null);
            DeleteCategoryCommand = new RelayCommand(ExecuteDeleteCategory, (p) => SelectedCategory != null);

            AddManagerCommand = new RelayCommand(ExecuteAddManager);
            EditManagerCommand = new RelayCommand(ExecuteEditManager, (p) => SelectedManager != null);
            DeleteManagerCommand = new RelayCommand(ExecuteDeleteManager, (p) => SelectedManager != null);

            AddRegionCommand = new RelayCommand(ExecuteAddRegion);
            EditRegionCommand = new RelayCommand(ExecuteEditRegion, (p) => SelectedRegion != null);
            DeleteRegionCommand = new RelayCommand(ExecuteDeleteRegion, (p) => SelectedRegion != null);

            AddUserCommand = new RelayCommand(ExecuteAddUser);
            EditUserCommand = new RelayCommand(ExecuteEditUser, (p) => SelectedUser != null);
            DeleteUserCommand = new RelayCommand(ExecuteDeleteUser, (p) => SelectedUser != null);

            LoadAllData();
        }

        private void LoadAllData()
        {
            LoadProducts();
            LoadCategories();
            LoadManagers();
            LoadRegions();
            LoadUsers();
        }

        private void LoadProducts()
        {
            Products.Clear();
            var data = DataService.GetProductsDisplay();
            foreach (var item in data) Products.Add(item);
        }

        private void LoadCategories()
        {
            Categories.Clear();
            var data = DataService.GetCategories();
            foreach (var item in data) Categories.Add(item);
        }

        private void LoadManagers()
        {
            Managers.Clear();
            var data = DataService.GetManagersList();
            foreach (var item in data) Managers.Add(item);
        }

        private void LoadRegions()
        {
            Regions.Clear();
            var data = DataService.GetRegionsList();
            foreach (var item in data) Regions.Add(item);
        }

        private void LoadUsers()
        {
            Users.Clear();
            var data = DataService.GetUsersWithRoles();
            foreach (var item in data) Users.Add(item);
        }

        #region --- Логика Продуктов ---

        private void ExecuteAddProduct(object? parameter)
        {
            var newProduct = new Product();
            var vm = new ProductEditorViewModel(newProduct);
            var editorWindow = new ProductEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void ExecuteEditProduct(object? parameter)
        {
            if (SelectedProduct == null) return;

            var vm = new ProductEditorViewModel(SelectedProduct);
            var editorWindow = new ProductEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void ExecuteDeleteProduct(object? parameter)
        {
            if (SelectedProduct == null) return;
            var msg = $"Удалить продукт: {SelectedProduct.ProductName} (ID: {SelectedProduct.ProductID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteProduct(SelectedProduct.ProductID))
                    LoadProducts();
            }
        }

        private void ExecuteExportProducts(object? parameter)
        {
            ExcelExportService.Export(Products, "Экспорт_Продукции");
        }

        #endregion

        #region --- Логика Категорий ---

        private void ExecuteAddCategory(object? parameter)
        {
            var newCategory = new ProductCategory();
            var vm = new CategoryEditorViewModel(newCategory);
            var editorWindow = new CategoryEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadCategories();
                LoadProducts();
            }
        }

        private void ExecuteEditCategory(object? parameter)
        {
            if (SelectedCategory == null) return;

            var vm = new CategoryEditorViewModel(SelectedCategory);
            var editorWindow = new CategoryEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadCategories();
                LoadProducts();
            }
        }

        private void ExecuteDeleteCategory(object? parameter)
        {
            if (SelectedCategory == null) return;
            var msg = $"Удалить категорию: {SelectedCategory.CategoryName} (ID: {SelectedCategory.CategoryID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteCategory(SelectedCategory.CategoryID))
                {
                    LoadCategories();
                    LoadProducts();
                }
            }
        }

        #endregion

        #region --- Логика Менеджеров ---

        private void ExecuteAddManager(object? parameter)
        {
            var newManager = new Manager
            {
                HireDate = System.DateTime.Now
            };
            var vm = new ManagerEditorViewModel(newManager);
            var editorWindow = new ManagerEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadManagers();
            }
        }

        private void ExecuteEditManager(object? parameter)
        {
            if (SelectedManager == null) return;

            var vm = new ManagerEditorViewModel(SelectedManager);
            var editorWindow = new ManagerEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadManagers();
            }
        }

        private void ExecuteDeleteManager(object? parameter)
        {
            if (SelectedManager == null) return;
            var msg = $"Удалить менеджера: {SelectedManager.FullName} (ID: {SelectedManager.ManagerID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteManager(SelectedManager.ManagerID))
                    LoadManagers();
            }
        }

        #endregion

        #region --- Логика Регионов ---

        private void ExecuteAddRegion(object? parameter)
        {
            var newRegion = new Region();
            var vm = new RegionEditorViewModel(newRegion);
            var editorWindow = new RegionEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadRegions();
            }
        }

        private void ExecuteEditRegion(object? parameter)
        {
            if (SelectedRegion == null) return;

            var vm = new RegionEditorViewModel(SelectedRegion);
            var editorWindow = new RegionEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadRegions();
            }
        }

        private void ExecuteDeleteRegion(object? parameter)
        {
            if (SelectedRegion == null) return;
            var msg = $"Удалить регион: {SelectedRegion.RegionName} (ID: {SelectedRegion.RegionID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteRegion(SelectedRegion.RegionID))
                    LoadRegions();
            }
        }

        #endregion

        #region --- Логика Пользователей ---

        private void ExecuteAddUser(object? parameter)
        {
            var newUser = new User() { IsActive = true };
            var vm = new UserEditorViewModel(newUser);
            var editorWindow = new UserEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private void ExecuteEditUser(object? parameter)
        {
            if (SelectedUser == null) return;

            var vm = new UserEditorViewModel(SelectedUser);
            var editorWindow = new UserEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private void ExecuteDeleteUser(object? parameter)
        {
            if (SelectedUser == null) return;

            if (SelectedUser.Login.ToLower() == "admin")
            {
                MessageBox.Show("Нельзя удалить основного администратора.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var msg = $"Удалить пользователя: {SelectedUser.FullName} (Login: {SelectedUser.Login})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteUser(SelectedUser.UserID))
                    LoadUsers();
            }
        }

        #endregion

        private bool ShowConfirm(string message)
        {
            var dialog = new CustomMessageBox(message, "Подтверждение удаления");
            dialog.Owner = Application.Current.MainWindow;
            return dialog.ShowDialog() == true;
        }
    }
}