using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DataLens
{
    internal partial class MainWindow
    {
        int target = -1;
        bool classification;
        List<int> chosen;
        void ResetModels()
        {
            target = -1;
            chosen = null;
        }

        void ShowModelLab()
        {
            var candidates = data.Profiles.Where(c => c.Counts.Count >= 2 && (c.Numeric || c.Counts.Count <= 12)).ToList();
            if (candidates.Count == 0)
            {
                body.Children.Add(Card(Note("No usable target. Select data with varying numbers or 2–12 classes.")));
                return;
            }

            var pick = Select(candidates, Math.Max(0, candidates.FindIndex(c => target < 0 ? c.Name == "Revenue" : c.Index == target)), Double.NaN);
            var form = Stack();
            var output = Stack();
            body.Children.Add(Split(.68, Card(Stack(Field("Target", pick), form)), Card(output)));
            Action results = () =>
            {
                output.Children.Clear();
                if (model == null)
                {
                    output.Children.Add(Heading("Compare three models"));
                    output.Children.Add(Note("A constant baseline, ridge model and 24 randomized trees are tested on the same 20% holdout. Exact duplicates and unlabeled rows are removed before splitting. Numeric medians and category levels use training rows only."));
                    output.Children.Add(Note("Select features available at prediction time. Use 30–10,000 labeled rows and up to 20 predictors. Random splits are not appropriate for chronological data or repeated subjects."));
                    return;
                }

                var m = model;
                output.Children.Add(Heading("Holdout results"));
                output.Children.Add(Note(m.Target + "   /   " + FormatNumber(m.TrainingCount) + " train   /   " + FormatNumber(m.TestCount) + " test   /   " + m.ExcludedCount + " excluded"));
                Func<double, string> display = v => m.IsClassification ? v.ToString("P1", Dataset.Invariant) : FormatNumber(v);
                output.Children.Add(GridTable(new[] { "Model", m.PrimaryMetric, m.SecondaryMetric }, m.Scores.Select(s => new[] { s.Name, display(s.PrimaryScore), display(s.SecondaryScore) })));
                output.Children.Add(Note(m.IsClassification ? "Ranked by accuracy. Higher scores are better." : "Ranked by mean absolute error. Lower scores are better."));
                output.Children.Add(Heading("Feature importance"));
                output.Children.Add(Note(m.ImportanceModel + "   /   " + m.ImportanceUnit + " over five shuffles"));
                output.Children.Add(Bars(m.FeatureImportance.OrderByDescending(p => p.Value)));
                if (m.SkippedFeatures.Count > 0)
                    output.Children.Add(Note("Skipped constant or high-cardinality columns: " + String.Join(", ", m.SkippedFeatures)));
            };
            Action change = () =>
            {
                form.Children.Clear();
                var c = (ColumnProfile)pick.SelectedItem;
                if (target != c.Index)
                {
                    target = c.Index;
                    model = null;
                    classification = !c.Numeric || c.Counts.Count <= 12;
                    var postPurchaseFields = new[] { "Rating", "Returned", "Delivery days" };
                    bool predictSampleRevenue = demo && c.Name == "Revenue";
                    chosen = data.Profiles
                        .Where(a => a.Index != target && a.Kind != "Date" && a.Kind != "Empty" && a.Kind != "Text")
                        .Where(a => !a.Name.EndsWith("id", StringComparison.OrdinalIgnoreCase))
                        .Where(a => !predictSampleRevenue || !postPurchaseFields.Contains(a.Name))
                        .Take(15).Select(a => a.Index).ToList();
                }

                var tasks = new List<string>();
                if (c.Numeric)
                    tasks.Add("Regression");
                if (c.Counts.Count <= 12)
                    tasks.Add("Classification");
                var task = Select(tasks, tasks.IndexOf(classification ? "Classification" : "Regression"), Double.NaN);
                task.SelectionChanged += (s, e) =>
                {
                    classification = (string)task.SelectedItem == "Classification";
                    model = null;
                    results();
                };
                form.Children.Add(Field("Prediction task", task));
                form.Children.Add(Heading("Features"));
                var features = Stack();
                foreach (var col in data.Profiles.Where(f => f.Index != target))
                {
                    int j = col.Index;
                    var check = new CheckBox
                    {
                        Content = col.Name,
                        IsChecked = chosen.Contains(j),
                        Margin = new Thickness(0, 3, 0, 6)
                    };
                    check.Click += (s, e) =>
                    {
                        if (check.IsChecked == true)
                            chosen.Add(j);
                        else
                            chosen.Remove(j);
                        model = null;
                        results();
                    };
                    features.Children.Add(check);
                }

                form.Children.Add(new ScrollViewer { Content = features, MaxHeight = 310, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 14) });
                Button run = null;
                run = Btn("Compare models", async () =>
                {
                    run.Content = "Training…";
                    output.Children.Clear();
                    output.Children.Add(Note("Running locally. Please wait…"));
                    IsEnabled = false;
                    model = null;
                    try
                    {
                        model = await Task.Run(() => new ModelBenchmark().Run(data, target, chosen, classification));
                        results();
                    }
                    catch (Exception e)
                    {
                        output.Children.Clear();
                        output.Children.Add(Note(e.Message));
                    }
                    finally
                    {
                        IsEnabled = true;
                        run.Content = "Compare models";
                    }
                }, true);
                form.Children.Add(run);
                results();
            };
            pick.SelectionChanged += (s, e) => change();
            change();
        }
    }
}
