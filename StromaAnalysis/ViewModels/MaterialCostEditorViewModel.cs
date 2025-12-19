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
    public class MaterialCostEditorViewModel : ValidatableViewModel
    {
        private MaterialCost _currentCost;
        public MaterialCost CurrentCost
        {
            get => _currentCost;
            set => SetProperty(ref _currentCost, value);
        }

        public ObservableCollection<RawMaterial> RawMaterials { get; }

        private RawMaterial? _selectedMaterial;
        public RawMaterial? SelectedMaterial
        {
            get => _selectedMaterial;
            set
            {
                if (SetProperty(ref _selectedMaterial, value))
                    Validate();
            }
        }

        private DateTime? _costDateNullable;
        public DateTime? CostDateNullable
        {
            get => _costDateNullable;
            set
            {
                if (SetProperty(ref _costDateNullable, value))
                    Validate();
            }
        }

        private string _costPerUnitString;
        public string CostPerUnitString
        {
            get => _costPerUnitString;
            set
            {
                if (SetProperty(ref _costPerUnitString, value))
                    Validate();
            }
        }

        public string WindowTitle { get; }
        private bool _isNew;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public MaterialCostEditorViewModel(MaterialCost cost)
        {
            _currentCost = cost;
            _isNew = cost.CostID == 0;
            WindowTitle = _isNew ? "Новая затрата на сырье" : $"Редактировать затрату (ID: {cost.CostID})";
            RawMaterials = new ObservableCollection<RawMaterial>();
            _costDateNullable = _isNew ? DateTime.Today : cost.CostDate;
            _costPerUnitString = cost.CostPerUnit.ToString(CultureInfo.InvariantCulture);

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            LoadComboBoxes();
            Validate();
        }

        private void LoadComboBoxes()
        {
            var materialsFromDb = DataService.GetRawMaterials();
            RawMaterials.Clear();
            foreach (var m in materialsFromDb)
            {
                RawMaterials.Add(m);
            }

            if (!_isNew)
            {
                SelectedMaterial = RawMaterials.FirstOrDefault(m => m.MaterialID == CurrentCost.MaterialID);
            }
        }

        private bool CanExecuteSave(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteCancel(object? parameter)
        {
            CloseAction?.Invoke(false);
        }

        private void ExecuteSave(object? parameter)
        {
            if (!Validate())
            {
                (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                return;
            }

            CurrentCost.MaterialID = SelectedMaterial!.MaterialID;
            CurrentCost.CostDate = CostDateNullable!.Value;
            CurrentCost.CostPerUnit = decimal.Parse(_costPerUnitString, CultureInfo.InvariantCulture);

            bool success = DataService.SaveMaterialCost(CurrentCost);

            if (success)
            {
                CloseAction?.Invoke(true);
            }
            else
            {
                AddError(nameof(SaveCommand), "Ошибка сохранения данных в БД.");
            }
        }

        public override bool Validate()
        {
            ClearAllErrors();

            if (SelectedMaterial == null)
            {
                AddError(nameof(SelectedMaterial), "Сырье должно быть выбрано.");
            }

            if (CostDateNullable == null)
            {
                AddError(nameof(CostDateNullable), "Дата не может быть пустой.");
            }
            else if (CostDateNullable.Value > DateTime.Now)
            {
                AddError(nameof(CostDateNullable), "Дата не может быть в будущем.");
            }

            if (string.IsNullOrWhiteSpace(CostPerUnitString))
            {
                AddError(nameof(CostPerUnitString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(CostPerUnitString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cost))
            {
                AddError(nameof(CostPerUnitString), "Ошибка: Вводите только цифры.");
            }
            else if (cost <= 0)
            {
                AddError(nameof(CostPerUnitString), "Цена должна быть больше 0.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}