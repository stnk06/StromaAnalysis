using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using StromaAnalysis.ViewModels;
using StromaAnalysis.Views;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class CostsViewModel : ObservableObject
    {
        #region Коллекции

        public ObservableCollection<RawMaterial> RawMaterials { get; }
        public ObservableCollection<MaterialCostDisplay> MaterialCosts { get; }
        public ObservableCollection<OverheadCost> OverheadCosts { get; }

        #endregion

        #region Выбранные элементы

        private RawMaterial? _selectedRawMaterial;
        public RawMaterial? SelectedRawMaterial
        {
            get => _selectedRawMaterial;
            set => SetProperty(ref _selectedRawMaterial, value);
        }

        private MaterialCostDisplay? _selectedMaterialCost;
        public MaterialCostDisplay? SelectedMaterialCost
        {
            get => _selectedMaterialCost;
            set => SetProperty(ref _selectedMaterialCost, value);
        }

        private OverheadCost? _selectedOverheadCost;
        public OverheadCost? SelectedOverheadCost
        {
            get => _selectedOverheadCost;
            set => SetProperty(ref _selectedOverheadCost, value);
        }

        #endregion

        #region Команды (CRUD)

        public ICommand AddRawMaterialCommand { get; }
        public ICommand EditRawMaterialCommand { get; }
        public ICommand DeleteRawMaterialCommand { get; }

        public ICommand AddMaterialCostCommand { get; }
        public ICommand EditMaterialCostCommand { get; }
        public ICommand DeleteMaterialCostCommand { get; }

        public ICommand AddOverheadCostCommand { get; }
        public ICommand EditOverheadCostCommand { get; }
        public ICommand DeleteOverheadCostCommand { get; }

        #endregion

        public bool IsAdmin { get; }

        public CostsViewModel()
        {
            IsAdmin = UserSessionService.IsAdmin();

            RawMaterials = new ObservableCollection<RawMaterial>();
            MaterialCosts = new ObservableCollection<MaterialCostDisplay>();
            OverheadCosts = new ObservableCollection<OverheadCost>();

            AddRawMaterialCommand = new RelayCommand(ExecuteAddRawMaterial, (p) => IsAdmin);
            EditRawMaterialCommand = new RelayCommand(ExecuteEditRawMaterial, (p) => IsAdmin && SelectedRawMaterial != null);
            DeleteRawMaterialCommand = new RelayCommand(ExecuteDeleteRawMaterial, (p) => IsAdmin && SelectedRawMaterial != null);

            AddMaterialCostCommand = new RelayCommand(ExecuteAddMaterialCost, (p) => IsAdmin);
            EditMaterialCostCommand = new RelayCommand(ExecuteEditMaterialCost, (p) => IsAdmin && SelectedMaterialCost != null);
            DeleteMaterialCostCommand = new RelayCommand(ExecuteDeleteMaterialCost, (p) => IsAdmin && SelectedMaterialCost != null);

            AddOverheadCostCommand = new RelayCommand(ExecuteAddOverheadCost, (p) => IsAdmin);
            EditOverheadCostCommand = new RelayCommand(ExecuteEditOverheadCost, (p) => IsAdmin && SelectedOverheadCost != null);
            DeleteOverheadCostCommand = new RelayCommand(ExecuteDeleteOverheadCost, (p) => IsAdmin && SelectedOverheadCost != null);

            LoadAllCostsData();
        }

        private void LoadAllCostsData()
        {
            LoadRawMaterials();
            LoadMaterialCosts();
            LoadOverheadCosts();
        }

        private void LoadRawMaterials()
        {
            RawMaterials.Clear();
            var data = DataService.GetRawMaterials();
            foreach (var item in data) RawMaterials.Add(item);
        }

        private void LoadMaterialCosts()
        {
            MaterialCosts.Clear();
            var data = DataService.GetMaterialCostsDisplay();
            foreach (var item in data) MaterialCosts.Add(item);
        }

        private void LoadOverheadCosts()
        {
            OverheadCosts.Clear();
            var data = DataService.GetOverheadCosts();
            foreach (var item in data) OverheadCosts.Add(item);
        }

        #region --- Логика Сырья (RawMaterials) ---

        private void ExecuteAddRawMaterial(object? parameter)
        {
            var newMaterial = new RawMaterial();
            var vm = new RawMaterialEditorViewModel(newMaterial);
            var editorWindow = new RawMaterialEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadRawMaterials();
            }
        }

        private void ExecuteEditRawMaterial(object? parameter)
        {
            if (SelectedRawMaterial == null) return;

            var vm = new RawMaterialEditorViewModel(SelectedRawMaterial);
            var editorWindow = new RawMaterialEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadRawMaterials();
            }
        }

        private void ExecuteDeleteRawMaterial(object? parameter)
        {
            if (SelectedRawMaterial == null) return;
            var msg = $"Удалить сырье: {SelectedRawMaterial.MaterialName}?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteRawMaterial(SelectedRawMaterial.MaterialID))
                    LoadRawMaterials();
            }
        }

        #endregion

        #region --- Логика Затрат на сырье (MaterialCosts) ---

        private void ExecuteAddMaterialCost(object? parameter)
        {
            var newCost = new MaterialCost { CostDate = System.DateTime.Today };
            var vm = new MaterialCostEditorViewModel(newCost);
            var editorWindow = new MaterialCostEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadMaterialCosts();
            }
        }

        private void ExecuteEditMaterialCost(object? parameter)
        {
            if (SelectedMaterialCost == null) return;

            var vm = new MaterialCostEditorViewModel(SelectedMaterialCost);
            var editorWindow = new MaterialCostEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadMaterialCosts();
            }
        }

        private void ExecuteDeleteMaterialCost(object? parameter)
        {
            if (SelectedMaterialCost == null) return;
            var msg = $"Удалить затрату (ID: {SelectedMaterialCost.CostID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteMaterialCost(SelectedMaterialCost.CostID))
                    LoadMaterialCosts();
            }
        }

        #endregion

        #region --- Логика Накладных расходов (OverheadCosts) ---

        private void ExecuteAddOverheadCost(object? parameter)
        {
            var newCost = new OverheadCost { CostDate = System.DateTime.Today };
            var vm = new OverheadCostEditorViewModel(newCost);
            var editorWindow = new OverheadCostEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadOverheadCosts();
            }
        }

        private void ExecuteEditOverheadCost(object? parameter)
        {
            if (SelectedOverheadCost == null) return;

            var vm = new OverheadCostEditorViewModel(SelectedOverheadCost);
            var editorWindow = new OverheadCostEditorWindow
            {
                DataContext = vm,
                Owner = Application.Current.MainWindow
            };

            if (editorWindow.ShowDialog() == true)
            {
                LoadOverheadCosts();
            }
        }

        private void ExecuteDeleteOverheadCost(object? parameter)
        {
            if (SelectedOverheadCost == null) return;
            var msg = $"Удалить накладной расход (ID: {SelectedOverheadCost.OverheadID})?";
            if (ShowConfirm(msg))
            {
                if (DataService.DeleteOverheadCost(SelectedOverheadCost.OverheadID))
                    LoadOverheadCosts();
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