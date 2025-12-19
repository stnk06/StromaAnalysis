using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Globalization;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class OverheadCostEditorViewModel : ValidatableViewModel
    {
        private OverheadCost _currentCost;
        public OverheadCost CurrentCost
        {
            get => _currentCost;
            set => SetProperty(ref _currentCost, value);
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

        private string _totalAmountString;
        public string TotalAmountString
        {
            get => _totalAmountString;
            set
            {
                if (SetProperty(ref _totalAmountString, value))
                    Validate();
            }
        }

        public string WindowTitle { get; }
        private bool _isNew;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public OverheadCostEditorViewModel(OverheadCost cost)
        {
            _currentCost = cost;
            _isNew = cost.OverheadID == 0;
            WindowTitle = _isNew ? "Новый накладной расход" : $"Редактировать расход (ID: {cost.OverheadID})";
            _costDateNullable = _isNew ? DateTime.Today : cost.CostDate;
            _totalAmountString = cost.TotalAmount.ToString(CultureInfo.InvariantCulture);

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            Validate();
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

            CurrentCost.CostDate = CostDateNullable!.Value;
            CurrentCost.TotalAmount = decimal.Parse(_totalAmountString, CultureInfo.InvariantCulture);

            bool success = DataService.SaveOverheadCost(CurrentCost);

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

            if (string.IsNullOrWhiteSpace(CurrentCost.CostType))
            {
                AddError(nameof(CurrentCost.CostType), "Тип расхода не может быть пустым.");
            }
            else if (CurrentCost.CostType.Length > 150)
            {
                AddError(nameof(CurrentCost.CostType), "Тип расхода не должен превышать 150 символов.");
            }

            if (CostDateNullable == null)
            {
                AddError(nameof(CostDateNullable), "Дата не может быть пустой.");
            }
            else if (CostDateNullable.Value > DateTime.Now)
            {
                AddError(nameof(CostDateNullable), "Дата не может быть в будущем.");
            }

            if (string.IsNullOrWhiteSpace(TotalAmountString))
            {
                AddError(nameof(TotalAmountString), "Поле не может быть пустым.");
            }
            else if (!decimal.TryParse(TotalAmountString, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount))
            {
                AddError(nameof(TotalAmountString), "Ошибка: Вводите только цифры.");
            }
            else if (amount <= 0)
            {
                AddError(nameof(TotalAmountString), "Сумма должна быть больше 0.");
            }

            if (CurrentCost.Notes != null && CurrentCost.Notes.Length > 500)
            {
                AddError(nameof(CurrentCost.Notes), "Примечания не должны превышать 500 символов.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}