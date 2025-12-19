using StromaAnalysis.ViewModels;
using System;
using System.Windows;
using System.Windows.Input;

namespace StromaAnalysis.Views
{
    public partial class ProductionEditorWindow : Window
    {
        public ProductionEditorWindow()
        {
            InitializeComponent();

            this.DataContextChanged += (s, e) =>
            {
                if (e.NewValue is ProductionEditorViewModel vm)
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
            if (this.DataContext is ProductionEditorViewModel vm)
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