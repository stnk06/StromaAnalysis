using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class CategoryEditorViewModel : ValidatableViewModel
    {
        private ProductCategory _currentCategory;
        public ProductCategory CurrentCategory
        {
            get => _currentCategory;
            set => SetProperty(ref _currentCategory, value);
        }

        public string WindowTitle { get; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        private bool _isNew;

        public CategoryEditorViewModel(ProductCategory category)
        {
            _currentCategory = category;
            _isNew = category.CategoryID == 0;

            WindowTitle = _isNew ? "Добавить категорию" : $"Редактировать категорию (ID: {category.CategoryID})";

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
                success = DataService.AddCategory(CurrentCategory);
            }
            else
            {
                success = DataService.UpdateCategory(CurrentCategory);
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

            if (string.IsNullOrWhiteSpace(CurrentCategory.CategoryName))
            {
                AddError(nameof(CurrentCategory.CategoryName), "Название категории не может быть пустым.");
            }
            else if (CurrentCategory.CategoryName.Length > 150)
            {
                AddError(nameof(CurrentCategory.CategoryName), "Название не должно превышать 150 символов.");
            }

            if (CurrentCategory.Description != null && CurrentCategory.Description.Length > 500)
            {
                AddError(nameof(CurrentCategory.Description), "Описание не должно превышать 500 символов.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}