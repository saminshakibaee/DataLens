using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DataLens
{
    internal partial class MainWindow
    {
        void ShowCleaningOptions()
        {
            var missing = Select(new[] { "Keep missing cells", "Fill with median / mode", "Remove incomplete rows" }, 0, Double.NaN);
            var outliers = Select(new[] { "Keep outliers", "Cap at IQR fences", "Remove flagged rows" }, 0, Double.NaN);
            var dedup = new CheckBox
            {
                Content = "Remove duplicate rows",
                IsChecked = true,
                Margin = new Thickness(0, 2, 0, 14)
            };
            var counts = Stack();
            var preview = Stack();
            Dataset cleaned = null;
            var save = Btn("Save cleaned CSV", () => Save("DataLens-cleaned.csv", "CSV file|*.csv", path => DelimitedFile.Write(cleaned, path)), true);
            Action update = () =>
            {
                cleaned = data.Clean((MissingValueAction)missing.SelectedIndex, (OutlierAction)outliers.SelectedIndex, dedup.IsChecked == true);
                save.IsEnabled = cleaned.Rows.Count > 0;
                counts.Children.Clear();
                preview.Children.Clear();
                counts.Children.Add(GridTable(new[] { "Metric", "Original", "Cleaned" }, new[] { new[] { "Rows", FormatNumber(data.Rows.Count), FormatNumber(cleaned.Rows.Count) }, new[] { "Missing", FormatNumber(data.Missing), FormatNumber(cleaned.Missing) }, new[] { "Duplicates", FormatNumber(data.Duplicates), FormatNumber(cleaned.Duplicates) }, new[] { "Outliers", FormatNumber(data.Outliers), FormatNumber(cleaned.Outliers) } }));
                preview.Children.Add(save.IsEnabled ? GridTable(data.Headers, cleaned.Rows.Take(20)) : Note("No rows remain. Try less restrictive options."));
            };
            missing.SelectionChanged += (s, e) => update();
            outliers.SelectionChanged += (s, e) => update();
            dedup.Click += (s, e) => update();
            update();
            body.Children.Add(Split(.8, Card(Stack(Heading("Cleaning options"), Field("Missing values", missing), Field("Outliers", outliers), dedup, save)), Card(Stack(Heading("Before and after"), counts, Note("Fences are recalculated in the preview. Save a separate CSV to keep your changes.")))));
            body.Children.Add(Card(Stack(Heading("Cleaned preview · first 20 rows"), preview)));
        }
    }
}
