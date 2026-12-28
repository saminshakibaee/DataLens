using System;
using System.Collections.Generic;
using System.Linq;

namespace DataLens
{
    internal class ColumnProfile
    {
        public int Index;
        public string Name, Kind;
        public int Missing, Outliers;
        public List<KeyValuePair<string, int>> Counts;
        public double[] Sorted;
        public double Mean, StandardDeviation, Q1, Median, Q3, Low, High;
        public bool Numeric
        {
            get
            {
                return Kind == "Numeric";
            }
        }

        public bool IsOutlier(string s)
        {
            if (s == null || !Numeric) return false;
            double value = Dataset.ParseNumber(s);
            return value < Low || value > High;
        }

        public override string ToString()
        {
            return Name;
        }

        double Quantile(double probability)
        {
            double position = (Sorted.Length - 1) * probability;
            int lowerIndex = (int)position;
            return Sorted[lowerIndex] + (position - lowerIndex) * (Sorted[Math.Min(lowerIndex + 1, Sorted.Length - 1)] - Sorted[lowerIndex]);
        }

        public ColumnProfile(int index, string name, List<string[]> rows)
        {
            Index = index;
            Name = name;
            var values = rows.Select(r => r[index]).Where(s => s != null).ToArray();
            Missing = rows.Count - values.Length;
            Counts = values.GroupBy(s => s).Select(g => new KeyValuePair<string, int>(g.Key, g.Count())).OrderByDescending(x => x.Value).ToList();
            if (values.Length == 0)
            {
                Kind = "Empty";
                return;
            }

            if (values.All(Dataset.IsNumericValue))
            {
                Kind = "Numeric";
                Sorted = values.Select(Dataset.ParseNumber).OrderBy(x => x).ToArray();
                Mean = Sorted.Average();
                Q1 = Quantile(.25);
                Median = Quantile(.5);
                Q3 = Quantile(.75);
                StandardDeviation = values.Length > 1 ? Math.Sqrt(Sorted.Sum(x => (x - Mean) * (x - Mean)) / (values.Length - 1)) : Double.NaN;
                Low = Q1 - 1.5 * (Q3 - Q1);
                High = Q3 + 1.5 * (Q3 - Q1);
                Outliers = Sorted.Count(x => x < Low || x > High);
            }
            else if (values.All(Dataset.IsDate))
                Kind = "Date";
            else if (values.All(s => new[] { "true", "false", "yes", "no" }.Contains(s.ToLowerInvariant())))
                Kind = "Boolean";
            else
                Kind = Counts.Count <= Math.Max(20, values.Length * .35) ? "Category" : "Text";
        }
    }
}
