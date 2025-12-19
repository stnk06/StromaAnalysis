using System.Windows;

namespace StromaAnalysis.Views
{
    /// <summary>
    /// Interaction logic for CustomMessageBox.xaml
    /// </summary>
    public partial class CustomMessageBox : Window
    {
        public CustomMessageBox(string message, string title = "Подтверждение")
        {
            InitializeComponent();
            TxtTitle.Text = title;
            TxtMessage.Text = message;
        }

        private void YesButton_Click(object sender, RoutedEventArgs e)
        {
            // Пользователь нажал "Да"
            this.DialogResult = true;
            this.Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            // Пользователь нажал "Нет"
            this.DialogResult = false;
            this.Close();
        }
    }
}