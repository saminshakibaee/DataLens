using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace DataLens
{
    internal partial class MainWindow : Window
    {
        const string Ink = "#18293C", Muted = "#5C7083", Teal = "#087E76", Navy = "#102536", Edge = "#DFE7EE", Bg = "#F4F7FA";
        static readonly string[] Pages =
        {
            "Overview",
            "Columns",
            "Explore",
            "Correlations",
            "Model lab",
            "Clean data"
        };
        static readonly string[] Symbols =
        {
            "\uE80F",
            "\uE8FD",
            "\uE9D2",
            "\uE8A1",
            "\uE9D9",
            "\uE90F"
        };
        readonly StackPanel menu = new StackPanel(), body = new StackPanel(), top = new StackPanel();
        readonly ScrollViewer scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Dataset data;
        ModelResult model;
        int page, activeColumn;
        bool demo;
        public MainWindow()
        {
            Width = Math.Min(1340, SystemParameters.WorkArea.Width * .94);
            Height = Math.Min(920, SystemParameters.WorkArea.Height * .94);
            MinWidth = 940;
            MinHeight = 590;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Color(Bg);
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            using (var f = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                Icon = BitmapFrame.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            using (var styles = Assembly.GetExecutingAssembly().GetManifestResourceStream("Styles.xaml"))
                Resources = (ResourceDictionary)XamlReader.Load(styles);
            var shell = new DockPanel
            {
                Background = Color(Bg)
            };
            var sidebar = new Border
            {
                Background = Color(Navy),
                Width = 195,
                Padding = new Thickness(13, 23, 13, 18)
            };
            var logo = new Image
            {
                Source = Icon,
                Width = 39,
                Height = 39,
                Margin = new Thickness(0, 0, 6, 0)
            };
            var rail = new DockPanel();
            var brand = Row(logo, Text("DataLens", 23, "#FFFFFF", true));
            brand.Margin = new Thickness(2, 0, 0, 35);
            DockPanel.SetDock(brand, Dock.Top);
            rail.Children.Add(brand);
            var sample = Btn("Load sample data", () => SetData(DelimitedFile.LoadSample(), true));
            sample.Background = Color("#213F50");
            sample.Foreground = Brushes.White;
            sample.BorderThickness = new Thickness(0);
            var local = Text("●   Offline   /   Windows", 12, "#82DBCA");
            local.Margin = new Thickness(10, 18, 0, 0);
            var bottom = Stack(sample, local);
            DockPanel.SetDock(bottom, Dock.Bottom);
            rail.Children.Add(bottom);
            rail.Children.Add(menu);
            sidebar.Child = rail;
            DockPanel.SetDock(sidebar, Dock.Left);
            shell.Children.Add(sidebar);
            var open = Btn("Open file   Ctrl+O", Open);
            open.Margin = new Thickness(0, 0, 10, 0);
            var bar = new Border
            {
                Background = Brushes.White,
                Padding = new Thickness(26, 15, 26, 15),
                BorderBrush = Color(Edge),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = Line(top, Row(open, Btn("Export report", SaveReport, true)))
            };
            top.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(bar, Dock.Top);
            shell.Children.Add(bar);
            body.Margin = new Thickness(25, 21, 25, 25);
            scroll.Content = body;
            shell.Children.Add(scroll);
            Content = shell;
            AllowDrop = true;
            DragOver += (s, e) =>
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Drop += (s, e) =>
            {
                var a = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (a != null && a.Length > 0)
                    Load(a[0]);
            };
            PreviewKeyDown += (s, e) =>
            {
                if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O)
                {
                    Open();
                    e.Handled = true;
                }
            };
            SetData(DelimitedFile.LoadSample(), true);
        }

        void SetData(Dataset table, bool sample)
        {
            data = table;
            demo = sample;
            model = null;
            activeColumn = 0;
            ResetModels();
            Title = "DataLens   •   " + data.FileName;
            Navigate(0);
        }

        void Open()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Datasets (*.csv, *.tsv, *.xlsx)|*.csv;*.tsv;*.xlsx",
                Title = "Open a dataset"
            };
            if (dialog.ShowDialog(this) == true)
                Load(dialog.FileName);
        }

        int ChooseSheet(string[] names)
        {
            var w = new Window
            {
                Owner = this,
                Title = "Choose worksheet",
                Width = 375,
                Height = 190,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize
            };
            var sheets = Select(names, 0, Double.NaN);
            w.Content = new Border
            {
                Padding = new Thickness(20),
                Child = Stack(Field("Worksheet", sheets), Btn("Open", () => w.DialogResult = true, true))
            };
            return w.ShowDialog() == true ? sheets.SelectedIndex : -1;
        }

        internal void Load(string path)
        {
            try
            {
                if (new FileInfo(path).Length > 10485760)
                    throw new IOException("Please use a dataset up to 10 MiB.");
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (!new[]
                {
                    ".csv",
                    ".tsv",
                    ".xlsx"
                }.Contains(ext))
                    throw new IOException("Choose CSV, TSV or XLSX.");
                var next = ext == ".xlsx" ? ExcelWorkbook.Load(path, ChooseSheet) : DelimitedFile.Read(Path.GetFileName(path), File.ReadAllText(path, new System.Text.UTF8Encoding(false, true)));
                if (next != null)
                    SetData(next, false);
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "Cannot open dataset");
            }
        }

        void SaveReport()
        {
            Save("DataLens-report.xlsx", "Excel workbook|*.xlsx", path => ExcelWorkbook.WriteReport(path, data, model));
        }

        void Save(string name, string filter, Action<string> write)
        {
            var dialog = new SaveFileDialog
            {
                FileName = name,
                Filter = filter,
                OverwritePrompt = true,
                AddExtension = true
            };
            if (dialog.ShowDialog(this) != true)
                return;
            try
            {
                write(dialog.FileName);
                MessageBox.Show(this, "Saved to " + dialog.FileName, "DataLens");
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "Save failed");
            }
        }

        void Navigate(int index)
        {
            page = index;
            menu.Children.Clear();
            top.Children.Clear();
            body.Children.Clear();
            scroll.ScrollToTop();
            top.Children.Add(Text("Workspace    /    " + Pages[index], 14, Muted, true));
            for (int i = 0; i < Pages.Length; i++)
            {
                if (i == 0 || i == 4)
                {
                    var label = Text(i == 0 ? "A N A L Y S I S" : "T O O L S", 11, "#97ADBE", true);
                    label.Margin = new Thickness(12, i == 4 ? 24 : 0, 0, 11);
                    menu.Children.Add(label);
                }

                int j = i;
                var button = Btn("", () => Navigate(j));
                bool on = index == i;
                var icon = Text(Symbols[i], 16, on ? "#69E6CC" : "#B4CEDD");
                icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
                icon.Width = 30;
                button.Content = Row(icon, Text(Pages[i], 14, on ? "#79EBD3" : "#D7E5F0", on));
                button.Padding = new Thickness(13, 12, 0, 12);
                button.Margin = new Thickness(0, 0, 0, 5);
                button.HorizontalContentAlignment = HorizontalAlignment.Left;
                button.BorderThickness = new Thickness(0);
                button.Background = Color(on ? "#18484E" : Navy);
                menu.Children.Add(button);
            }

            string source = index == 0 ? (demo ? "Sample data" : "Local file") : data.FileName;
            string dimensions = FormatNumber(data.Rows.Count) + " rows   ×   " + data.Profiles.Count + " columns";
            var title = Stack(Text(index == 0 ? data.FileName : Pages[index], 27, Ink, true),
                Note(source + "    /    " + dimensions));
            body.Children.Add(Line(title, Btn("Preview data", Preview)));
            new Action[]
            {
                Overview,
                Columns,
                Explore,
                Correlations,
                ShowModelLab,
                ShowCleaningOptions
            }[index]();
        }

        void Preview()
        {
            var w = new Window
            {
                Title = data.FileName + "  •  First 500 rows",
                Owner = this,
                Width = ActualWidth * .88,
                Height = ActualHeight * .8,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            w.Content = GridTable(data.Headers, data.Rows.Take(500), Double.PositiveInfinity);
            w.ShowDialog();
        }
    }
}
