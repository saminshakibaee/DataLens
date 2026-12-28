using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace DataLens
{
    internal partial class MainWindow
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 2)
                return 2;
            var folder = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(folder);
            try
            {
                var app = new Application();
                new MainWindow().RunSmokeTests(folder, args[1]);
                return 0;
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(folder, "failure.txt"), error.ToString());
                return 1;
            }
        }

        static void Require(bool ok, string msg)
        {
            if (!ok)
                throw new Exception(msg);
        }

        void RunSmokeTests(string folder, string fixture)
        {
            string dir = Path.GetFullPath(folder);
            Directory.CreateDirectory(dir);
            Require(data.Rows.Count == 1300 && data.Duplicates == 12 && data.Missing == 252 && data.Outliers == 43, "Sample stats");
            Require(DelimitedFile.Read("test", "a,b\r\n\"test,\ntext\",۱۲٫۵\n\"hello\",3").NumericColumns[0].Mean == 7.75, "Unicode CSV");
            var labels = DelimitedFile.Read("labels", "Item\tItem\t\n001\tblue\t3\n002\tgreen\t4");
            Require(labels.Headers.SequenceEqual(new[] { "Item", "Item (2)", "Column 3" }), "Unique TSV headers");
            Require(!labels.Profiles[0].Numeric, "Leading zeros must not be discarded");
            Require(DelimitedFile.EscapeCell("=1+2") == "\"'=1+2\"", "Spreadsheet formula guard");
            bool rejected = false;
            try
            {
                DelimitedFile.Read("bad", "one,two\n1,\"unterminated");
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }

            Require(rejected, "Reject malformed CSV");
            var extremes = DelimitedFile.Read("outlier", "value\n1\n2\n3\n4\n100");
            var capped = extremes.Clean(MissingValueAction.Keep, OutlierAction.CapAtFences, false);
            Require(capped.Rows[4][0] == "7" && extremes.Rows[4][0] == "100", "IQR capping");
            var removed = extremes.Clean(MissingValueAction.Keep, OutlierAction.RemoveRows, false);
            Require(removed.Rows.Count == 4, "Drop flagged rows");
            var cleaned = data.Clean(MissingValueAction.FillWithMedianOrMode, OutlierAction.CapAtFences, true);
            Require(cleaned.Rows.Count == 1288 && cleaned.Missing == 0, "Cleaning");
            DelimitedFile.Write(cleaned, Path.Combine(dir, "cleaned.csv"));
            Require(data.Rows.Count == 1300 && data.Missing == 252, "Cleaning preserves the source");
            var test = DelimitedFile.Read("r", "a,b,c\n1,8,2\n2,6,2\n3,4,2\n,3,2");
            int n;
            Require(Math.Abs(test.Correlation(0, 1, out n) + 1) < 1e-8 && n == 3 && Double.IsNaN(test.Correlation(1, 2, out n)), "Pearson");
            var lab = new ModelBenchmark().Run(data, 6, new List<int> { 1, 2, 3, 4, 5 }, false);
            Require(lab.TrainingCount + lab.TestCount == 1288 && lab.Scores[0].PrimaryScore < 45 && lab.FeatureImportance["Units"] > 30, "Regression");
            var classifier = new ModelBenchmark().Run(data, 9, new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 }, true);
            Require(classifier.Scores[0].PrimaryScore > .7 && classifier.Scores.Count == 3, "Classification");
            // Place one invalid value in a known holdout row, never in the training split.
            var shuffle = new Random(42);
            var order = Enumerable.Range(0, 30).ToArray();
            for (int i = 29; i > 0; i--)
            {
                int j = shuffle.Next(i + 1);
                int value = order[i];
                order[i] = order[j];
                order[j] = value;
            }

            int heldOut = order[0];
            var mixedRows = Enumerable.Range(0, 30).Select(i => new[] { i == heldOut ? "unknown" : i.ToString(), (i * 2).ToString() }).ToList();
            var mixed = new Dataset("mixed", new[] { "x", "y" }, mixedRows);
            var mixedResult = new ModelBenchmark().Run(mixed, 1, new List<int> { 0 }, false);
            Require(mixedResult.Scores.All(s => !Double.IsNaN(s.PrimaryScore) && !Double.IsInfinity(s.PrimaryScore)), "Unknown holdout values");
            ExcelWorkbook.WriteReport(Path.Combine(dir, "report.xlsx"), data, lab);
            var report = ExcelWorkbook.Load(Path.Combine(dir, "report.xlsx"), a => 1);
            Require(report.Rows.Count == 10 && report.Headers.Length == 12, "XLSX readback");
            var sales = ExcelWorkbook.Load(fixture, names => Array.IndexOf(names, "فروش"));
            Require(sales.Rows[0][1] == "تهران" && sales.Profiles[0].Kind == "Date"
                && sales.NumericColumns.First().Mean == 5, "Persian XLSX and worksheet selection");
            Require(ExcelWorkbook.Load(fixture, names => -1) == null, "Cancel sheet selection");

            Width = 1280;
            Height = 880;
            WindowStyle = WindowStyle.None;
            ShowInTaskbar = false;
            Opacity = 0;
            ShowActivated = false;
            Show();
            var shell = (FrameworkElement)Content;
            var screenshots = new[]
            {
                "overview",
                "columns",
                "explore",
                "correlations",
                "model-lab",
                "clean-data"
            };
            for (int j = 0; j < screenshots.Length; j++)
            {
                if (j == 4)
                {
                    target = 6;
                    chosen = new List<int>
                    {
                        1,
                        2,
                        3,
                        4,
                        5
                    };
                    model = lab;
                }

                var button = menu.Children.OfType<System.Windows.Controls.Button>().ElementAt(j);
                button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                Require(page == j, "Navigation " + j);
                shell.Measure(new Size(1280, 880));
                shell.Arrange(new Rect(0, 0, 1280, 880));
                shell.UpdateLayout();
                var bitmap = new RenderTargetBitmap(1280, 880, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(shell);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var fs = File.Create(Path.Combine(dir, screenshots[j] + ".png")))
                    encoder.Save(fs);
            }

            SetData(DelimitedFile.Read("labels", "Name,Group\nWashington,West\nNew York,East"), false);
            for (int j = 0; j < 6; j++)
            {
                Navigate(j);
                UpdateLayout();
            }

            File.WriteAllText(Path.Combine(dir, "checks.txt"), "PASS: sample, CSV/TSV, cleaning, correlation, regression, classification, XLSX, six WPF views and text-only input.");
            Close();
        }
    }
}
