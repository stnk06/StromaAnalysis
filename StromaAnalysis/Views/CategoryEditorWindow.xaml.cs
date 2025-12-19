using StromaAnalysis.ViewModels;
using System;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.Views
{
    public partial class CategoryEditorWindow : Window
    {
        public CategoryEditorWindow()
        {
            InitializeComponent();

            this.DataContextChanged += (s, e) =>
            {
                if (e.NewValue is CategoryEditorViewModel vm)
                {
                    vm.CloseAction = (dialogResult) =>
                    {
                        try
                        {
                            this.DialogResult = dialogResult;
                        }
                        catch (InvalidOperationException)
                        {
                        }
                        this.Close();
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
            if (this.DataContext is CategoryEditorViewModel vm)
            {
                vm.CancelCommand.Execute(null);
            }
            else
            {
                this.Close();
            }
        }
    }
}