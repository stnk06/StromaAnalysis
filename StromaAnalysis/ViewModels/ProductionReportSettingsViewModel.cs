using StromaAnalysis.Core;
using System;
using System.Windows.Input;

namespace StromaAnalysis.ViewModels
{
    public class ProductionReportSettingsViewModel : ValidatableViewModel
    {
        private DateTime? _startDate;
        public DateTime? StartDate
        {
            get => _startDate;
            set
            {
                if (SetProperty(ref _startDate, value))
                    Validate();
            }
        }

        private DateTime? _endDate;
        public DateTime? EndDate
        {
            get => _endDate;
            set
            {
                if (SetProperty(ref _endDate, value))
                    Validate();
            }
        }

        public ICommand GenerateCommand { get; }
        public ICommand CancelCommand { get; }
        public Action<bool>? CloseAction { get; set; }

        public ProductionReportSettingsViewModel()
        {
            StartDate = DateTime.Today.AddDays(-30);
            EndDate = DateTime.Today;

            GenerateCommand = new RelayCommand(ExecuteGenerate, CanExecuteGenerate);
            CancelCommand = new RelayCommand(ExecuteCancel);

            Validate();
        }

        private bool CanExecuteGenerate(object? parameter)
        {
            return !HasErrors;
        }

        private void ExecuteGenerate(object? parameter)
        {
            if (!Validate()) return;
            CloseAction?.Invoke(true);
        }

        private void ExecuteCancel(object? parameter)
        {
            CloseAction?.Invoke(false);
        }

        public override bool Validate()
        {
            ClearAllErrors();

            if (StartDate == null)
            {
                AddError(nameof(StartDate), "Дата начала не может быть пустой.");
            }
            if (EndDate == null)
            {
                AddError(nameof(EndDate), "Дата окончания не может быть пустой.");
            }

            if (StartDate.HasValue && EndDate.HasValue && StartDate.Value > EndDate.Value)
            {
                AddError(nameof(EndDate), "Дата окончания не может быть раньше даты начала.");
            }

            OnPropertyChanged(nameof(HasErrors));
            (GenerateCommand as RelayCommand)?.RaiseCanExecuteChanged();
            return !HasErrors;
        }
    }
}