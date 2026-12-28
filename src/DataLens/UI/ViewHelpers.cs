using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DataLens
{
    internal partial class MainWindow
    {
        static Brush Color(string hex)
        {
            var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        static string FormatNumber(double x)
        {
            return Dataset.FormatNumber(x);
        }

        static TextBlock Text(string text, double size = 14, string color = Ink, bool bold = false)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = Color(color),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        static TextBlock Note(string s)
        {
            var t = Text(s, 13, Muted);
            t.TextWrapping = TextWrapping.Wrap;
            t.Margin = new Thickness(0, 5, 0, 12);
            t.LineHeight = 20;
            return t;
        }

        static StackPanel Stack(params UIElement[] elements)
        {
            var p = new StackPanel();
            foreach (var el in elements)
                if (el != null)
                    p.Children.Add(el);
            return p;
        }

        static StackPanel Row(params UIElement[] elements)
        {
            var p = Stack(elements);
            p.Orientation = Orientation.Horizontal;
            return p;
        }

        static Grid Split(double ratio, UIElement left, UIElement right)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ratio, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(left);
            Grid.SetColumn(right, 2);
            grid.Children.Add(right);
            return grid;
        }

        static DockPanel Line(UIElement left, UIElement right)
        {
            var p = new DockPanel();
            DockPanel.SetDock(right, Dock.Right);
            p.Children.Add(right);
            p.Children.Add(left);
            return p;
        }

        static Border Card(UIElement child, double pad = 19)
        {
            return new Border
            {
                Child = child,
                Background = Brushes.White,
                BorderBrush = Color(Edge),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(pad),
                Margin = new Thickness(0, 0, 0, 16)
            };
        }

        static Button Btn(string label, Action action, bool primary = false)
        {
            var btn = new Button
            {
                Content = label,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(15, 9, 15, 9),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = primary ? Brushes.White : Color(Ink),
                Background = primary ? Color(Teal) : Brushes.White,
                BorderBrush = primary ? Color(Teal) : Color("#CFDCE5"),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => action();
            return btn;
        }

        static ComboBox Select(System.Collections.IEnumerable values, int selected = 0, double width = 164)
        {
            var box = new ComboBox
            {
                ItemsSource = values,
                MinHeight = 33,
                Padding = new Thickness(9, 6, 9, 6),
                FontSize = 13,
                Foreground = Color(Ink),
                Width = width
            };
            box.SelectedIndex = selected;
            return box;
        }

        static StackPanel Field(string title, UIElement box)
        {
            var t = Text(title, 13, Muted, true);
            t.Margin = new Thickness(0, 0, 0, 6);
            var p = Stack(t, box);
            p.Margin = new Thickness(0, 0, 0, 15);
            return p;
        }

        static TextBlock Heading(string s)
        {
            var t = Text(s, 17, Ink, true);
            t.Margin = new Thickness(0, 0, 0, 11);
            return t;
        }

        static UIElement GridTable(string[] columns, IEnumerable<string[]> source, double maxHeight = 380)
        {
            var grid = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserDeleteRows = false,
                CanUserReorderColumns = false,
                CanUserSortColumns = false,
                RowHeight = 35,
                ColumnHeaderHeight = 35,
                BorderThickness = new Thickness(0),
                Background = Brushes.White,
                Foreground = Color(Ink),
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = Color("#EAF0F5"),
                MaxHeight = maxHeight,
                FontSize = 13,
                AlternatingRowBackground = Color("#F9FBFD")
            };
            var cell = new Style(typeof(TextBlock));
            cell.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            cell.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(9, 0, 9, 0)));
            cell.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
            cell.Setters.Add(new Setter(TextBlock.ToolTipProperty, new System.Windows.Data.Binding("Text") { RelativeSource = System.Windows.Data.RelativeSource.Self }));
            for (int j = 0; j < columns.Length; j++)
            {
                grid.Columns.Add(new DataGridTextColumn { Header = columns[j], MinWidth = j == 0 ? 169 : columns.Length < 4 ? 110 : 86, Width = new DataGridLength(j == 0 ? 1.5 : 1, DataGridLengthUnitType.Star), Binding = new System.Windows.Data.Binding("[" + j + "]"), ElementStyle = cell });
            }

            grid.ItemsSource = source.ToList();
            return grid;
        }
    }
}
