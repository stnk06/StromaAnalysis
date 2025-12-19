using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using StromaAnalysis.ViewModels;
using StromaAnalysis.Views;

namespace StromaAnalysis
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var cultureInfo = new CultureInfo("ru-RU");

            Thread.CurrentThread.CurrentCulture = cultureInfo;
            Thread.CurrentThread.CurrentUICulture = cultureInfo;

            CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(
                    System.Windows.Markup.XmlLanguage.GetLanguage(cultureInfo.Name))
                );
            Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var loginWindow = new LoginWindow();
            var loginViewModel = new LoginViewModel();
            loginWindow.DataContext = loginViewModel;

            bool? dialogResult = loginWindow.ShowDialog();

            if (dialogResult == true)
            {
                var mainWindow = new MainWindow();
                Application.Current.MainWindow = mainWindow;
                Application.Current.ShutdownMode = ShutdownMode.OnMainWindowClose;

                mainWindow.Show();
            }
            else
            {
                Application.Current.Shutdown();
            }
        }
    }
}