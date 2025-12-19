using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace StromaAnalysis.Core
{
    public class StockLevelToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is decimal stock)
            {
                if (stock > 1000)
                {
                    return new SolidColorBrush(Color.FromRgb(40, 167, 69));
                }
                if (stock > 0 && stock <= 1000)
                {
                    return new SolidColorBrush(Color.FromRgb(255, 193, 7));
                }
                if (stock <= 0)
                {
                    return new SolidColorBrush(Color.FromRgb(220, 53, 69));
                }
            }
            return Brushes.Black;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}