using StromaAnalysis.Services;
using StromaAnalysis.ViewModels;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StromaAnalysis.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
        }

        private void ExportPdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.DataContext is not DashboardViewModel vm)
            {
                MessageBox.Show("ViewModel не найден.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!vm.IsContentLoaded)
            {
                MessageBox.Show("Данные еще не загружены.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                byte[]? salesDynamicsImage = CaptureChart(SalesDynamicsChart);
                byte[]? topProductsImage = CaptureChart(TopProductsChart);

                PdfExportService.GenerateDashboardReport(
                    vm.KpiData,
                    vm.SalesDynamicsData,
                    vm.TopProductsData,
                    salesDynamicsImage,
                    topProductsImage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании снимка графика: {ex.Message}", "Ошибка PDF", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private byte[]? CaptureChart(FrameworkElement chart)
        {
            if (chart == null || chart.ActualWidth == 0 || chart.ActualHeight == 0)
                return null;

            double width = chart.ActualWidth;
            double height = chart.ActualHeight;

            RenderTargetBitmap rtb = new RenderTargetBitmap((int)width, (int)height, 96d, 96d, PixelFormats.Pbgra32);
            rtb.Render(chart);

            PngBitmapEncoder pngEncoder = new PngBitmapEncoder();
            pngEncoder.Frames.Add(BitmapFrame.Create(rtb));

            using (MemoryStream ms = new MemoryStream())
            {
                pngEncoder.Save(ms);
                return ms.ToArray();
            }
        }
    }
}