using StromaAnalysis.Core;
using StromaAnalysis.Models;
using StromaAnalysis.Services;
using System;
using System.Windows.Controls;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class LoginViewModel : ValidatableViewModel
    {
        private string _login = "admin";
        public string Login
        {
            get => _login;
            set
            {
                if (SetProperty(ref _login, value))
                    Validate();
            }
        }

        private string? _errorMessage;
        public string? ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        private bool _isLoggingIn;
        public bool IsLoggingIn
        {
            get => _isLoggingIn;
            set => SetProperty(ref _isLoggingIn, value);
        }

        public ICommand LoginCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public LoginViewModel()
        {
            LoginCommand = new RelayCommand(ExecuteLogin, CanExecuteLogin);
        }

        private bool CanExecuteLogin(object? parameter)
        {
            return !string.IsNullOrWhiteSpace(Login) && !IsLoggingIn && !HasErrors;
        }

        private async void ExecuteLogin(object? parameter)
        {
            if (parameter is not PasswordBox passwordBox) return;
            string password = passwordBox.Password;

            if (!Validate(password)) return;

            IsLoggingIn = true;
            (LoginCommand as RelayCommand)?.RaiseCanExecuteChanged();
            ErrorMessage = null;

            (User? user, string? error) result = await System.Threading.Tasks.Task.Run(() =>
                DataService.TryLogin(Login, password)
            );

            IsLoggingIn = false;
            (LoginCommand as RelayCommand)?.RaiseCanExecuteChanged();

            if (result.user != null)
            {
                UserSessionService.Login(result.user);
                CloseAction?.Invoke(true);
            }
            else
            {
                ErrorMessage = result.error ?? "Неизвестная ошибка входа.";
            }
        }

        public bool Validate(string password)
        {
            ClearAllErrors();

            if (string.IsNullOrWhiteSpace(Login))
            {
                AddError(nameof(Login), "Логин не может быть пустым.");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                AddError("Password", "Пароль не может быть пустым.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (LoginCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }

        public override bool Validate()
        {
            ClearErrors(nameof(Login));
            if (string.IsNullOrWhiteSpace(Login))
            {
                AddError(nameof(Login), "Логин не может быть пустым.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (LoginCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}