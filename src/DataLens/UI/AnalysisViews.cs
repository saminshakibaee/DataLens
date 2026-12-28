using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DataLens
{
    internal partial class MainWindow
    {
        void Overview()
        {
            var missingPercent = data.Missing * 100.0 / data.Rows.Count / data.Profiles.Count;
            var rows = Stat("Total rows", data.Rows.Count, FormatNumber(data.Duplicates) + " duplicate rows", Teal);
            var columns = Stat("Columns", data.Profiles.Count, data.NumericColumns.Count + " numeric", "#6755BC");
            var missing = Stat("Missing values", data.Missing, missingPercent.ToString("0.0") + "% of cells", "#B6731B");
            var outliers = Stat("Outliers", data.Outliers, "1.5 × IQR rule", "#CD5261");
            body.Children.Add(Split(1, Split(1, rows, columns), Split(1, missing, outliers)));
            var dates = data.Profiles.FirstOrDefault(c => c.Kind == "Date");
            var cats = data.Profiles.Where(c => c.Counts.Count > 0 && !c.Numeric && c.Kind != "Date").ToList();
            if (cats.Count == 0)
                cats = data.Profiles.Where(c => c.Counts.Count > 0).ToList();
            var breakdown = Select(cats, 0, 114);
            var right = Stack();
            Action update = () =>
            {
                right.Children.Clear();
                right.Children.Add(TopValues((ColumnProfile)breakdown.SelectedItem, 5));
            };
            breakdown.SelectionChanged += (s, e) => update();
            update();
            var pane = Stack(Line(Text("Top values", 16, Ink, true), breakdown), Note("Number of rows"), right);
            UIElement left;
            if (data.NumericColumns.Any())
            {
                var metric = Select(data.NumericColumns, Math.Max(0, data.NumericColumns.FindIndex(c => c.Name == "Revenue")), 138);
                var chart = Stack();
                Action refresh = () =>
                {
                    chart.Children.Clear();
                    chart.Children.Add(Chart((ColumnProfile)metric.SelectedItem, dates, dates == null ? PlotKind.Histogram : PlotKind.MonthlyTrend, 223));
                };
                metric.SelectionChanged += (s, e) => refresh();
                refresh();
                left = Stack(Line(Text(dates == null ? "Distribution" : "Monthly trend", 17, Ink, true), metric), Note(dates == null ? "Number of rows per bin" : "Sum by " + dates.Name), chart);
            }
            else
                left = Stack(Heading("Data completeness"), Bars(data.Profiles.Take(5).Select(c => new KeyValuePair<string, double>(c.Name, data.Rows.Count - c.Missing))));
            body.Children.Add(Split(1.7, Card(left), Card(pane)));
            body.Children.Add(Card(Stack(Heading("Column overview"), GridTable(new[] { "Column", "Type", "Distinct", "Missing", "Outliers", "Mean", "Median" }, data.Profiles.Select(c => new[] { c.Name, c.Kind, FormatNumber(c.Counts.Count), FormatNumber(c.Missing), c.Numeric ? FormatNumber(c.Outliers) : "—", c.Numeric ? FormatNumber(c.Mean) : "—", c.Numeric ? FormatNumber(c.Median) : "—" })))));
        }

        void Columns()
        {
            var box = Select(data.Profiles, activeColumn, Double.NaN);
            var view = Stack();
            body.Children.Add(Card(Field("Inspect a column", box)));
            body.Children.Add(view);
            Action update = () =>
            {
                var c = (ColumnProfile)box.SelectedItem;
                activeColumn = c.Index;
                var stats = new List<string[]>
                {
                    new[]
                    {
                        "Type",
                        c.Kind
                    },
                    new[]
                    {
                        "Unique",
                        FormatNumber(c.Counts.Count)
                    },
                    new[]
                    {
                        "Missing",
                        FormatNumber(c.Missing)
                    },
                    new[]
                    {
                        "Most frequent",
                        c.Counts.Count > 0 ? c.Counts[0].Key : "—"
                    }
                };
                if (c.Numeric)
                {
                    var labels = new[]
                    {
                        "Mean",
                        "Sample SD",
                        "Minimum",
                        "Q1",
                        "Median",
                        "Q3",
                        "Maximum",
                        "Lower fence",
                        "Upper fence",
                        "Outliers"
                    };
                    double[] vals =
                    {
                        c.Mean,
                        c.StandardDeviation,
                        c.Sorted.First(),
                        c.Q1,
                        c.Median,
                        c.Q3,
                        c.Sorted.Last(),
                        c.Low,
                        c.High,
                        c.Outliers
                    };
                    for (int i = 0; i < vals.Length; i++)
                        stats.Add(new[] { labels[i], FormatNumber(vals[i]) });
                }

                view.Children.Clear();
                var right = Stack(Heading(c.Numeric ? "Distribution" : "Most frequent values"), c.Numeric ? Chart(c, null, PlotKind.Histogram, 230) : TopValues(c, 12));
                if (c.Outliers > 0)
                    right.Children.Add(Stack(Heading("Outliers · first 100 flagged rows"), GridTable(new[] { "Data row", "Value" }, data.Rows.Select((r, i) => new[] { (i + 1).ToString(), r[c.Index] }).Where(r => c.IsOutlier(r[1])).Take(100), 200)));
                view.Children.Add(Split(.77, Card(GridTable(new[] { "Statistic", "Value" }, stats, 540)), Card(right)));
            };
            box.SelectionChanged += (s, e) => update();
            update();
        }

        void Explore()
        {
            var modes = new List<string>
            {
                "Top values"
            };
            var dates = data.Profiles.Where(c => c.Kind == "Date").ToList();
            if (data.NumericColumns.Count > 0)
            {
                modes.Add("Histogram");
                modes.Add("Scatter plot");
                if (dates.Count > 0)
                {
                    modes.Add("Monthly sum");
                    modes.Add("Monthly mean");
                }
            }

            var mode = Select(modes, modes.Count > 1 ? 1 : 0, Double.NaN);
            var fields = Stack();
            var chart = Stack();
            body.Children.Add(Card(Stack(Field("Chart", mode), fields, chart)));
            Action change = () =>
            {
                fields.Children.Clear();
                int m = mode.SelectedIndex;
                var a = Select(m == 0 ? data.Profiles : m >= 3 ? dates : data.NumericColumns, 0, Double.NaN);
                var b = Select(data.NumericColumns, m == 2 && data.NumericColumns.Count > 1 ? 1 : 0, Double.NaN);
                var f = Field(m == 2 ? "X axis" : m >= 3 ? "Date" : "Column", a);
                if (m < 2)
                    fields.Children.Add(f);
                else
                    fields.Children.Add(Split(1, f, Field("Y axis", b)));
                Action refresh = () =>
                {
                    var x = (ColumnProfile)a.SelectedItem;
                    var y = (ColumnProfile)b.SelectedItem;
                    chart.Children.Clear();
                    chart.Children.Add(Note(new[] { "Top 15 counts", "Row counts by bin · labels mark lower bounds", "Up to 2,000 complete pairs", "Sum over the latest 60 observed months", "Average over the latest 60 observed months" }[m]));
                    switch (m)
                    {
                        case 0:
                            chart.Children.Add(TopValues(x, 15));
                            break;
                        case 1:
                            chart.Children.Add(Chart(x, null, PlotKind.Histogram, 330));
                            break;
                        case 2:
                            chart.Children.Add(Chart(y, x, PlotKind.Scatter, 330));
                            break;
                        default:
                            chart.Children.Add(Chart(y, x, PlotKind.MonthlyTrend, 330, m == 4));
                            break;
                    }
                };
                a.SelectionChanged += (s, e) => refresh();
                b.SelectionChanged += (s, e) => refresh();
                refresh();
            };
            mode.SelectionChanged += (s, e) => change();
            change();
        }

        void Correlations()
        {
            if (data.NumericColumns.Count < 2)
            {
                body.Children.Add(Card(Note("At least two numeric columns are needed.")));
                return;
            }

            var cols = data.NumericColumns.Take(20).ToArray();
            var grid = new System.Windows.Controls.Primitives.UniformGrid
            {
                Columns = cols.Length + 1
            };
            grid.Children.Add(Text("Pearson r", 12, Muted, true));
            foreach (var c in cols)
                grid.Children.Add(Text(c.Name, 12, Muted, true));
            var pairs = new List<Tuple<double, string[]>>();
            foreach (var a in cols)
            {
                grid.Children.Add(Text(a.Name, 12, Ink, true));
                foreach (var b in cols)
                {
                    int n;
                    double v = data.Correlation(a.Index, b.Index, out n);
                    string str = Double.IsNaN(v) ? "—" : v.ToString("0.000", Dataset.Invariant);
                    if (a.Index < b.Index && !Double.IsNaN(v))
                        pairs.Add(Tuple.Create(Math.Abs(v), new[] { a.Name, b.Name, str, FormatNumber(n) }));
                    var fill = Color(v < 0 ? "#CC593B" : "#087F78").Clone();
                    fill.Opacity = Double.IsNaN(v) ? .04 : .07 + .93 * Math.Abs(v);
                    grid.Children.Add(new Border { Background = fill, CornerRadius = new CornerRadius(5), Margin = new Thickness(2), Height = 43, Child = Text(str, 13, Math.Abs(v) > .64 ? "#FFFFFF" : Ink, true), Padding = new Thickness(9, 0, 0, 0), ToolTip = a.Name + " × " + b.Name + "   /   " + n + " pairs" });
                }
            }

            grid.MinWidth = (cols.Length + 1) * 105;
            body.Children.Add(Card(Stack(Heading("Pearson correlation"), Note("Pairwise complete rows · first 20 numeric columns · hover for pair counts"), new ScrollViewer { Content = grid, MaxHeight = 410, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto })));
            body.Children.Add(Card(Stack(Heading("Strongest relationships"), GridTable(new[] { "Column A", "Column B", "Pearson r", "Pairs" }, pairs.OrderByDescending(x => x.Item1).Take(20).Select(x => x.Item2)))));
        }
    }
}
