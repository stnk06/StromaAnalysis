using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class RawMaterialEditorViewModel : ValidatableViewModel
    {
        private RawMaterial _currentMaterial;
        public RawMaterial CurrentMaterial
        {
            get => _currentMaterial;
            set => SetProperty(ref _currentMaterial, value);
        }

        public string WindowTitle { get; }
        private bool _isNew;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public RawMaterialEditorViewModel(RawMaterial material)
        {
            _currentMaterial = material;
            _isNew = material.MaterialID == 0;
            WindowTitle = _isNew ? "Новое сырье" : $"Редактировать: {material.MaterialName}";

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

            bool success = DataService.SaveRawMaterial(CurrentMaterial);

            if (success)
            {
                CloseAction?.Invoke(true);
            }
            else
            {
                AddError(nameof(SaveCommand), "Ошибка сохранения. Возможно, сырье с таким названием уже существует.");
            }
        }

        public override bool Validate()
        {
            ClearAllErrors();

            if (string.IsNullOrWhiteSpace(CurrentMaterial.MaterialName))
            {
                AddError(nameof(CurrentMaterial.MaterialName), "Название сырья не может быть пустым.");
            }
            if (string.IsNullOrWhiteSpace(CurrentMaterial.UnitOfMeasure))
            {
                AddError(nameof(CurrentMaterial.UnitOfMeasure), "Ед. измерения не может быть пустой.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}