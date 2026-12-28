using System;
using System.Collections.Generic;
using System.Linq;

namespace DataLens
{
    internal class ModelBenchmark
    {
        readonly Random random = new Random(42);
        bool isClassification;
        int classCount, featureCount;
        double[][] trainingFeatures;
        double[] trainingTargets, holdoutTargets;
        int[] ShuffleIndices(int count)
        {
            var a = Enumerable.Range(0, count).ToArray();
            for (int i = count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1), t = a[i];
                a[i] = a[j];
                a[j] = t;
            }

            return a;
        }

        double BaselinePrediction(IEnumerable<double> values)
        {
            if (!isClassification)
                return values.Average();
            var counts = new int[classCount];
            foreach (double v in values)
                counts[(int)v]++;
            return Array.IndexOf(counts, counts.Max());
        }

        // Fit the normal equations with a unit penalty on feature weights, not the intercept.
        Func<double[], double> FitRidge()
        {
            var a = new double[featureCount + 1, featureCount + classCount + 1];
            for (int i = 0; i < trainingFeatures.Length; i++)
            {
                for (int j = 0; j <= featureCount; j++)
                {
                    double v = j == featureCount ? 1 : trainingFeatures[i][j];
                    if (v == 0)
                        continue;
                    for (int l = 0; l <= featureCount; l++)
                        a[j, l] += v * (l == featureCount ? 1 : trainingFeatures[i][l]);
                    a[j, featureCount + 1 + (isClassification ? (int)trainingTargets[i] : 0)] += v * (isClassification ? 1 : trainingTargets[i]);
                }
            }

            for (int j = 0; j < featureCount; j++)
                a[j, j]++;
            for (int j = 0; j <= featureCount; j++)
            {
                double pivot = a[j, j];
                for (int l = j; l <= featureCount + classCount; l++)
                    a[j, l] /= pivot;
                for (int i = 0; i <= featureCount; i++)
                    if (i != j)
                    {
                        double f = a[i, j];
                        for (int l = j; l <= featureCount + classCount; l++)
                            a[i, l] -= f * a[j, l];
                    }
            }

            return row =>
            {
                var s = new double[classCount];
                for (int m = 0; m < classCount; m++)
                {
                    s[m] = a[featureCount, featureCount + 1 + m];
                    for (int j = 0; j < featureCount; j++)
                        s[m] += row[j] * a[j, featureCount + 1 + m];
                }

                return isClassification ? Array.IndexOf(s, s.Max()) : s[0];
            };
        }

        double SplitCost(List<int> ids)
        {
            double ss = 0;
            var sums = new double[classCount];
            foreach (int i in ids)
            {
                if (isClassification)
                    sums[(int)trainingTargets[i]]++;
                else
                {
                    ss += trainingTargets[i] * trainingTargets[i];
                    sums[0] += trainingTargets[i];
                }
            }

            return (isClassification ? ids.Count : ss) - sums.Sum(t => t * t) / ids.Count;
        }

        Func<double[], double> FitTree(List<int> ids, int depth)
        {
            double best = SplitCost(ids), cut = 0;
            int split = -1;
            List<int> left = null, right = null;
            if (depth < 7 && ids.Count >= 10 && best > 1e-10)
            {
                foreach (int j in ShuffleIndices(featureCount).Take((int)Math.Ceiling(Math.Sqrt(featureCount))))
                {
                    double lo = ids.Min(i => trainingFeatures[i][j]), hi = ids.Max(i => trainingFeatures[i][j]);
                    if (lo == hi)
                        continue;
                    for (int s = 0; s < 6; s++)
                    {
                        double t = lo + random.NextDouble() * (hi - lo);
                        var a = new List<int>();
                        var b = new List<int>();
                        foreach (int i in ids)
                            (trainingFeatures[i][j] <= t ? a : b).Add(i);
                        if (a.Count < 3 || b.Count < 3)
                            continue;
                        double cost = SplitCost(a) + SplitCost(b);
                        if (cost < best)
                        {
                            best = cost;
                            split = j;
                            cut = t;
                            left = a;
                            right = b;
                        }
                    }
                }
            }

            if (split < 0)
            {
                double v = BaselinePrediction(ids.Select(i => trainingTargets[i]));
                return row => v;
            }

            var l = FitTree(left, depth + 1);
            var r = FitTree(right, depth + 1);
            return row => row[split] <= cut ? l(row) : r(row);
        }

        void Evaluate(ModelScore s, double[][] test)
        {
            var pred = test.Select(s.Predict).ToArray();
            if (isClassification)
            {
                s.PrimaryScore = pred.Where((v, i) => v == holdoutTargets[i]).Count() / (double)pred.Length;
                s.SecondaryScore = Enumerable.Range(0, classCount).Average(c =>
                {
                    int truePositives = pred.Where((v, i) => v == c && holdoutTargets[i] == c).Count();
                    int actualCount = holdoutTargets.Count(v => v == c);
                    int predictedCount = pred.Count(v => v == c);
                    return 2.0 * truePositives / (actualCount + predictedCount);
                });
            }
            else
            {
                var err = pred.Select((v, i) => Math.Abs(v - holdoutTargets[i])).ToArray();
                s.PrimaryScore = err.Average();
                s.SecondaryScore = Math.Sqrt(err.Average(e => e * e));
            }
        }

        public ModelResult Run(Dataset data, int target, List<int> features, bool classification)
        {
            isClassification = classification;
            var result = new ModelResult
            {
                Target = data.Headers[target],
                IsClassification = isClassification
            };
            var seen = new HashSet<string>();
            var rows = data.Rows.Where(r => r[target] != null && seen.Add(Dataset.RecordKey(r))).ToList();
            result.ExcludedCount = data.Rows.Count - rows.Count;
            if (rows.Count < 30 || rows.Count > 10000)
                throw new ArgumentException("Choose a target with 30 to 10,000 labeled rows after deduplication.");
            var labels = isClassification ? rows.Select(r => r[target]).Distinct().ToList() : new List<string>();
            classCount = isClassification ? labels.Count : 1;
            if (isClassification && (classCount < 2 || classCount > 12))
                throw new ArgumentException("Classification requires 2 to 12 labels.");
            Func<string[], double> encodeTarget = r => isClassification ? labels.IndexOf(r[target]) : Dataset.ParseNumber(r[target]);
            if (!isClassification && (rows.Any(r => Double.IsNaN(encodeTarget(r))) || rows.Select(encodeTarget).Distinct().Count() < 2))
                throw new ArgumentException("Regression needs a varying numeric target.");
            // Split before fitting category levels, imputation or scaling.
            var train = new List<string[]>();
            var test = new List<string[]>();
            for (int c = 0; c < classCount; c++)
            {
                var a = isClassification ? rows.Where(r => encodeTarget(r) == c).ToList() : rows;
                if (a.Count < 5)
                    throw new ArgumentException("Each class needs at least five labeled rows.");
                int take = (int)Math.Round(a.Count * .2);
                var ix = ShuffleIndices(a.Count);
                test.AddRange(ix.Take(take).Select(i => a[i]));
                train.AddRange(ix.Skip(take).Select(i => a[i]));
            }

            result.TrainingCount = train.Count;
            result.TestCount = test.Count;
            var encoders = new List<Func<string[], double>>();
            var groups = new Dictionary<string, int[]>();
            foreach (int f in features.Distinct().Where(t => t != target))
            {
                int j = f, start = encoders.Count;
                var vals = train.Select(r => r[j]).Where(v => v != null).ToArray();
                var categories = vals.Distinct().ToList();
                bool numeric = vals.All(Dataset.IsNumericValue);
                if (categories.Count < 2 || (!numeric && categories.Count > 16))
                {
                    result.SkippedFeatures.Add(data.Headers[j]);
                    continue;
                }

                if (numeric)
                {
                    var a = vals.Select(Dataset.ParseNumber).OrderBy(v => v).ToArray();
                    double mean = a.Average(), median = (a[a.Length / 2] + a[(a.Length - 1) / 2]) / 2;
                    double sd = Math.Sqrt(a.Average(v => (v - mean) * (v - mean)));
                    if (sd == 0)
                    {
                        result.SkippedFeatures.Add(data.Headers[j]);
                        continue;
                    }

                    // A value seen only in the holdout can be non-numeric. Use the training median.
                    encoders.Add(r =>
                    {
                        double value = Dataset.ParseNumber(r[j]);
                        return ((Double.IsNaN(value) ? median : value) - mean) / sd;
                    });
                }
                else
                {
                    if (vals.Length < train.Count)
                        categories.Add(null);
                    foreach (var item in categories)
                    {
                        string value = item;
                        encoders.Add(r => r[j] == value ? 1.0 : 0.0);
                    }
                }

                groups[data.Headers[j]] = Enumerable.Range(start, encoders.Count - start).ToArray();
            }

            featureCount = encoders.Count;
            if (featureCount == 0 || featureCount > 80 || groups.Count > 20)
                throw new ArgumentException("Select 1–20 varying features, with up to 80 encoded columns and 16 levels per category.");
            Func<string[], double[]> transform = r => encoders.Select(fn => fn(r)).ToArray();
            trainingFeatures = train.Select(transform).ToArray();
            trainingTargets = train.Select(encodeTarget).ToArray();
            var holdout = test.Select(transform).ToArray();
            holdoutTargets = test.Select(encodeTarget).ToArray();
            double baseline = BaselinePrediction(trainingTargets);
            var trees = Enumerable.Range(0, 24).Select(t =>
            {
                var sample = trainingFeatures.Select(v => random.Next(trainingFeatures.Length)).ToList();
                return FitTree(sample, 0);
            }).ToList();
            result.Scores.Add(new ModelScore { Name = "Constant baseline", Predict = r => baseline });
            result.Scores.Add(new ModelScore { Name = isClassification ? "Ridge classifier" : "Ridge regression", Predict = FitRidge() });
            result.Scores.Add(new ModelScore { Name = "Randomized forest", Predict = r => BaselinePrediction(trees.Select(tree => tree(r))) });
            foreach (var s in result.Scores)
                Evaluate(s, holdout);
            double direction = isClassification ? -1 : 1;
            result.Scores = result.Scores.OrderBy(s => s.PrimaryScore * direction).ToList();
            var winner = result.Scores.First(s => s.Name != "Constant baseline");
            result.ImportanceModel = winner.Name;
            // Shuffle all encoded dimensions of each original feature together.
            foreach (var group in groups)
            {
                double delta = 0;
                for (int b = 0; b < 5; b++)
                {
                    var order = ShuffleIndices(test.Count);
                    var copy = holdout.Select(r => (double[])r.Clone()).ToArray();
                    for (int i = 0; i < copy.Length; i++)
                        foreach (int j in group.Value)
                            copy[i][j] = holdout[order[i]][j];
                    var shuffled = new ModelScore
                    {
                        Predict = winner.Predict
                    };
                    Evaluate(shuffled, copy);
                    delta += (shuffled.PrimaryScore - winner.PrimaryScore) * direction;
                }

                result.FeatureImportance[group.Key] = delta / 5 * (isClassification ? 100 : 1);
            }

            foreach (var s in result.Scores)
                s.Predict = null;
            return result;
        }
    }
}
