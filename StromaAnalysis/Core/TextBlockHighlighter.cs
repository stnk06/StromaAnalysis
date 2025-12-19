using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace StromaAnalysis.Core
{
    public static class TextBlockHighlighter
    {
        public static readonly DependencyProperty SelectionProperty =
            DependencyProperty.RegisterAttached(
                "Selection",
                typeof(string),
                typeof(TextBlockHighlighter),
                new PropertyMetadata(new PropertyChangedCallback(SelectText)));

        public static void SetSelection(DependencyObject element, string value)
        {
            element.SetValue(SelectionProperty, value);
        }

        public static string GetSelection(DependencyObject element)
        {
            return (string)element.GetValue(SelectionProperty);
        }

        private static void SelectText(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d == null) return;
            if (!(d is TextBlock textBlock)) return;

            string? searchText = (string)e.NewValue;
            string text = textBlock.Text;

            if (string.IsNullOrEmpty(text)) return;

            if (string.IsNullOrEmpty(searchText))
            {
                textBlock.Inlines.Clear();
                textBlock.Inlines.Add(text);
                return;
            }

            textBlock.Inlines.Clear();

            try
            {
                string pattern = Regex.Escape(searchText);
                string[] split = Regex.Split(text, $"({pattern})", RegexOptions.IgnoreCase);

                foreach (string sub in split)
                {
                    if (string.Equals(sub, searchText, StringComparison.OrdinalIgnoreCase))
                    {
                        Run run = new Run(sub);
                        run.Background = Brushes.Yellow;
                        run.Foreground = Brushes.Black;
                        textBlock.Inlines.Add(run);
                    }
                    else
                    {
                        textBlock.Inlines.Add(sub);
                    }
                }
            }
            catch
            {
                textBlock.Inlines.Clear();
                textBlock.Inlines.Add(text);
            }
        }
    }
}