using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class RegionEditorViewModel : ValidatableViewModel
    {
        private Region _currentRegion;
        public Region CurrentRegion
        {
            get => _currentRegion;
            set => SetProperty(ref _currentRegion, value);
        }

        public string WindowTitle { get; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        private bool _isNew;

        public RegionEditorViewModel(Region region)
        {
            _currentRegion = region;
            _isNew = region.RegionID == 0;

            WindowTitle = _isNew ? "Добавить регион" : $"Редактировать регион (ID: {region.RegionID})";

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
                success = DataService.AddRegion(CurrentRegion);
            }
            else
            {
                success = DataService.UpdateRegion(CurrentRegion);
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

            if (string.IsNullOrWhiteSpace(CurrentRegion.RegionName))
            {
                AddError(nameof(CurrentRegion.RegionName), "Название региона не может быть пустым.");
            }
            else if (CurrentRegion.RegionName.Length > 200)
            {
                AddError(nameof(CurrentRegion.RegionName), "Название не должно превышать 200 символов.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}