using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class UserEditorViewModel : ValidatableViewModel
    {
        private User _currentUser;
        public User CurrentUser
        {
            get => _currentUser;
            set => SetProperty(ref _currentUser, value);
        }

        public ObservableCollection<SelectableRoleViewModel> Roles { get; }

        public string WindowTitle { get; }
        private bool _isNew;

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public UserEditorViewModel(User user)
        {
            _currentUser = user;
            _isNew = user.UserID == 0;
            WindowTitle = _isNew ? "Новый пользователь" : $"Редактировать: {user.FullName}";

            Roles = new ObservableCollection<SelectableRoleViewModel>();

            SaveCommand = new RelayCommand(ExecuteSave, CanExecuteSave);
            CancelCommand = new RelayCommand(ExecuteCancel);

            LoadRoles();
        }

        private void LoadRoles()
        {
            var allRoles = DataService.GetRoles();
            var userRoleIds = _isNew ? new List<int>() : DataService.GetUserRoleIds(CurrentUser.UserID);

            Roles.Clear();
            foreach (var role in allRoles)
            {
                var selectableRole = new SelectableRoleViewModel(role)
                {
                    IsSelected = userRoleIds.Contains(role.RoleID)
                };

                selectableRole.PropertyChanged += (s, e) =>
                {
                    Validate();
                    (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                };
                Roles.Add(selectableRole);
            }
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
            if (parameter is not PasswordBox passwordBox)
            {
                AddError(nameof(SaveCommand), "Ошибка: Не удалось получить PasswordBox.");
                return;
            }
            string newPassword = passwordBox.Password;

            if (!Validate(newPassword))
            {
                (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                return;
            }

            if (_isNew)
            {
                CurrentUser.PasswordHash = SecurityHelper.ComputeSha256Hash(newPassword);
            }
            else if (!string.IsNullOrEmpty(newPassword))
            {
                CurrentUser.PasswordHash = SecurityHelper.ComputeSha256Hash(newPassword);
            }
            else
            {
                CurrentUser.PasswordHash = string.Empty;
            }

            var selectedRoleIds = Roles
                .Where(r => r.IsSelected)
                .Select(r => r.RoleID)
                .ToList();

            bool success = DataService.SaveUser(CurrentUser, selectedRoleIds);

            if (success)
            {
                CloseAction?.Invoke(true);
            }
            else
            {
                AddError(nameof(SaveCommand), "Ошибка сохранения. Возможно, логин занят.");
            }
        }

        private bool Validate(string? password)
        {
            ClearAllErrors();

            if (string.IsNullOrWhiteSpace(CurrentUser.FullName))
            {
                AddError(nameof(CurrentUser.FullName), "Ф.И.О. не может быть пустым.");
            }

            if (string.IsNullOrWhiteSpace(CurrentUser.Login))
            {
                AddError(nameof(CurrentUser.Login), "Логин не может быть пустым.");
            }

            if (!Roles.Any(r => r.IsSelected))
            {
                AddError("Roles", "Выберите хотя бы одну роль.");
            }

            if (password != null)
            {
                if (_isNew && string.IsNullOrWhiteSpace(password))
                {
                    AddError(nameof(SaveCommand), "Пароль обязателен для нового пользователя.");
                }

                if (password.Length > 0 && password.Length < 5)
                {
                    AddError(nameof(SaveCommand), "Пароль должен быть не менее 5 символов.");
                }
            }

            OnPropertyChanged(nameof(HasErrors));
            return !HasErrors;
        }

        public override bool Validate()
        {
            return Validate(null);
        }
    }
}