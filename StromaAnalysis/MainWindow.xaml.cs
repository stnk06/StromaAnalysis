using StromaAnalysis.ViewModels;
using System.Windows;

namespace StromaAnalysis;


public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var mainViewModel = new MainViewModel();

        this.DataContext = mainViewModel;

        this.Loaded += (s, e) =>
        {
            mainViewModel.LoadDefaultView();
        };
    }
}