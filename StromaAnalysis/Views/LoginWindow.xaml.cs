using StromaAnalysis.ViewModels;
using System;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            this.DataContextChanged += (s, e) =>
            {
                if (e.NewValue is LoginViewModel vm)
                {
                    vm.CloseAction = (dialogResult) =>
                    {
                        if (Dispatcher.CheckAccess())
                        {
                            try { this.DialogResult = dialogResult; } catch { }
                            this.Close();
                        }
                        else
                        {
                            Dispatcher.Invoke(() =>
                            {
                                try { this.DialogResult = dialogResult; } catch { }
                                this.Close();
                            });
                        }
                    };
                }
            };
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}