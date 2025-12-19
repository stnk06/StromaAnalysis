using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class ManagerEditorViewModel : ValidatableViewModel
    {
        private Manager _currentManager;
        public Manager CurrentManager
        {
            get => _currentManager;
            set => SetProperty(ref _currentManager, value);
        }

        public string WindowTitle { get; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        private bool _isNew;

        public ManagerEditorViewModel(Manager manager)
        {
            _currentManager = manager;
            _isNew = manager.ManagerID == 0;

            WindowTitle = _isNew ? "Добавить менеджера" : $"Редактировать менеджера (ID: {manager.ManagerID})";

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            Validate();
        }

        private bool CanExecuteSave(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteSave(object? parameter)
        {
            if (!Validate()) return;

            bool success;
            if (_isNew)
            {
                success = DataService.AddManager(CurrentManager);
            }
            else
            {
                success = DataService.UpdateManager(CurrentManager);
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

            if (string.IsNullOrWhiteSpace(CurrentManager.FullName))
            {
                AddError(nameof(CurrentManager.FullName), "Ф.И.О. менеджера не может быть пустым.");
            }
            else if (CurrentManager.FullName.Length > 250)
            {
                AddError(nameof(CurrentManager.FullName), "Ф.И.О. не должно превышать 250 символов.");
            }

            if (CurrentManager.Phone != null && CurrentManager.Phone.Length > 50)
            {
                AddError(nameof(CurrentManager.Phone), "Телефон не должен превышать 50 символов.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}