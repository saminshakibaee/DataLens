using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DataLens
{
    internal enum PlotKind
    {
        Histogram,
        Scatter,
        MonthlyTrend
    }

    internal partial class MainWindow
    {
        static readonly string[] ChartColors =
        {
            "#0AA18C",
            "#7460C4",
            "#E49E46",
            "#5297CF",
            "#D46081",
            "#63A5AF"
        };
        static UIElement Stat(string label, int value, string sub, string color)
        {
            var v = Text(FormatNumber(value), 28, Ink, true);
            v.Margin = new Thickness(0, 5, 0, 3);
            return Card(Stack(Text(label, 13, color, true), v, Text(sub, 12, Muted)), 15);
        }

        static UIElement Bars(IEnumerable<KeyValuePair<string, double>> values, string unit = "")
        {
            var a = values.ToList();
            var panel = Stack();
            if (a.Count == 0)
                return Note("No complete values.");
            double max = Math.Max(a.Max(k => Math.Abs(k.Value)), 1e-15);
            int i = 0;
            foreach (var pair in a)
            {
                var value = Text(FormatNumber(pair.Value) + unit, 13, Ink, true);
                value.HorizontalAlignment = HorizontalAlignment.Right;
                var label = Text(pair.Key, 13);
                label.ToolTip = pair.Key;
                var bar = new Grid
                {
                    Height = 9,
                    Background = Color("#EAF0F5"),
                    Margin = new Thickness(0, 6, 0, 0)
                };
                double w = Math.Abs(pair.Value) / max;
                bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });
                bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - w, GridUnitType.Star) });
                bar.Children.Add(new Border { Background = Color(pair.Value < 0 ? "#D67739" : ChartColors[i++ % ChartColors.Length]), CornerRadius = new CornerRadius(3) });
                var group = Stack(Line(label, value), bar);
                group.Margin = new Thickness(0, 6, 0, 9);
                panel.Children.Add(group);
            }

            return panel;
        }

        static void At(Canvas canvas, FrameworkElement child, double x, double y)
        {
            Canvas.SetLeft(child, x);
            Canvas.SetTop(child, y);
            canvas.Children.Add(child);
        }

        static UIElement Plot(List<Tuple<double, double, string>> points, PlotKind plotKind, double height)
        {
            if (points.Count == 0)
                return Note("No complete pairs to plot.");
            var canvas = new Canvas
            {
                Height = height,
                ClipToBounds = true,
                Margin = new Thickness(0, 8, 0, 0)
            };
            canvas.SizeChanged += (s, e) =>
            {
                canvas.Children.Clear();
                double width = canvas.ActualWidth, left = 60, right = width - 24, topEdge = 11, bottom = height - 31;
                if (right <= left)
                    return;
                bool scatter = plotKind == PlotKind.Scatter, histogram = plotKind == PlotKind.Histogram;
                double min = points.Min(t => t.Item2), max = points.Max(t => t.Item2);
                if (!scatter)
                {
                    min = Math.Min(0, min);
                    max = Math.Max(0, max);
                }

                if (min == max)
                {
                    min -= 1;
                    max += 1;
                }

                double xmin = points.Min(t => t.Item1), xmax = points.Max(t => t.Item1);
                Func<double, double> toScreenX = t => left + (right - left) * (histogram ? (t + .5) / points.Count : (xmin == xmax ? .5 : (t - xmin) / (xmax - xmin)));
                Func<double, double> toScreenY = t => bottom - (bottom - topEdge) * (t - min) / (max - min);
                Func<double, string> compact = t => Math.Abs(t) > 999999 ? (t / 1000000).ToString("0.#") + "M" : Math.Abs(t) > 999 ? (t / 1000).ToString("0.#") + "k" : FormatNumber(t);
                for (int i = 0; i < 5; i++)
                {
                    double y = topEdge + i * (bottom - topEdge) / 4;
                    At(canvas, new Line { X2 = right - left, Stroke = Color("#DDE8ED"), StrokeDashArray = new DoubleCollection { 4, 4 } }, left, y);
                    var label = Text(compact(max - i * (max - min) / 4), 11, Muted);
                    label.Width = left - 8;
                    label.TextAlignment = TextAlignment.Right;
                    At(canvas, label, 0, y - 8);
                    if (scatter && (i == 0 || xmin != xmax))
                        At(canvas, Text(compact(xmin + i * (xmax - xmin) / 4), 11, Muted), left + i * (right - left) / 4 - 10, bottom + 9);
                }

                if (plotKind == PlotKind.MonthlyTrend)
                {
                    var line = new Polyline
                    {
                        Stroke = Color("#0B9B89"),
                        StrokeThickness = 2.7,
                        StrokeLineJoin = PenLineJoin.Round
                    };
                    var area = new Polygon
                    {
                        Fill = new LinearGradientBrush(System.Windows.Media.Color.FromArgb(78, 20, 183, 161), System.Windows.Media.Color.FromArgb(4, 20, 183, 161), 90)
                    };
                    area.Points.Add(new Point(toScreenX(xmin), toScreenY(0)));
                    foreach (var t in points)
                    {
                        var point = new Point(toScreenX(t.Item1), toScreenY(t.Item2));
                        line.Points.Add(point);
                        area.Points.Add(point);
                    }

                    area.Points.Add(new Point(toScreenX(xmax), toScreenY(0)));
                    canvas.Children.Add(area);
                    canvas.Children.Add(line);
                }

                int j = 0, skip = Math.Max(1, (int)Math.Ceiling(points.Count * 54.0 / (right - left)));
                foreach (var t in points)
                {
                    double x = toScreenX(t.Item1), y = toScreenY(t.Item2);
                    string tip = t.Item3 + "   •   " + FormatNumber(t.Item2);
                    if (histogram)
                    {
                        double w = (right - left) / points.Count * .88;
                        At(canvas, new Rectangle { Width = w, Height = Math.Max(.5, bottom - y), Fill = Color("#13AA94"), RadiusX = 3, RadiusY = 3, ToolTip = tip }, x - w / 2, y);
                    }
                    else
                        At(canvas, new Ellipse { Width = 9, Height = 9, Fill = scatter ? Color("#80098F83") : Brushes.White, Stroke = Color("#0C9886"), StrokeThickness = scatter ? .4 : 2.3, ToolTip = tip }, x - 4.5, y - 4.5);
                    if (!scatter && j++ % skip == 0)
                    {
                        var label = Text(t.Item3, 11, Muted);
                        label.Width = 62;
                        label.TextAlignment = TextAlignment.Center;
                        At(canvas, label, x - 31, bottom + 9);
                    }
                }
            };
            return canvas;
        }

        UIElement Chart(ColumnProfile column, ColumnProfile axis, PlotKind plotKind, double height, bool average = false)
        {
            var points = new List<Tuple<double, double, string>>();
            if (plotKind == PlotKind.Histogram)
            {
                int bins = column.Sorted.First() == column.Sorted.Last() ? 1 : 12;
                double step = (column.Sorted.Last() - column.Sorted.First()) / bins;
                var count = new int[bins];
                foreach (double v in column.Sorted)
                    count[step == 0 ? 0 : Math.Min(bins - 1, (int)((v - column.Sorted.First()) / step))]++;
                for (int j = 0; j < bins; j++)
                    points.Add(Tuple.Create((double)j, (double)count[j], FormatNumber(column.Sorted.First() + step * j)));
            }
            else if (plotKind == PlotKind.Scatter)
            {
                var pairs = data.Rows.Where(r => r[column.Index] != null && r[axis.Index] != null).ToList();
                int stride = Math.Max(1, (int)Math.Ceiling(pairs.Count / 2000.0));
                for (int j = 0; j < pairs.Count; j += stride)
                {
                    string[] r = pairs[j];
                    points.Add(Tuple.Create(Dataset.ParseNumber(r[axis.Index]), Dataset.ParseNumber(r[column.Index]), r[axis.Index]));
                }
            }
            else if (plotKind == PlotKind.MonthlyTrend)
            {
                var months = data.Rows
                    .Where(r => r[column.Index] != null && r[axis.Index] != null)
                    .GroupBy(r => r[axis.Index].Substring(0, 7))
                    .OrderBy(g => g.Key).ToList();
                foreach (var g in months.Skip(Math.Max(0, months.Count - 60)))
                {
                    var vals = g.Select(r => Dataset.ParseNumber(r[column.Index]));
                    string label = DateTime.ParseExact(g.Key + "-01", "yyyy-MM-dd", Dataset.Invariant).ToString(months.Count <= 12 ? "MMM" : "MMM yy", Dataset.Invariant);
                    points.Add(Tuple.Create((double)points.Count, average ? vals.Average() : vals.Sum(), label));
                }
            }

            return Plot(points, plotKind, height);
        }

        UIElement TopValues(ColumnProfile column, int limit)
        {
            return Bars(column.Counts.Take(limit).Select(pair => new KeyValuePair<string, double>(pair.Key, pair.Value)));
        }

    }
}
