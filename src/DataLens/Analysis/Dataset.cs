using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DataLens
{
    internal class Dataset
    {
        public static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        public string FileName;
        public string[] Headers;
        public List<string[]> Rows;
        public List<ColumnProfile> Profiles, NumericColumns;
        public int Missing, Duplicates, Outliers;
        public static bool IsNumericValue(string value)
        {
            bool paddedIdentifier = value.Length > 1 && value[0] == '0' && value.All(Char.IsDigit);
            return !paddedIdentifier && !Double.IsNaN(ParseNumber(value));
        }

        public static double ParseNumber(string s)
        {
            if (String.IsNullOrEmpty(s))
                return Double.NaN;
            if (s.Any(c => c > 127))
                s = new string(s.Select(NormalizeDigit).ToArray());
            double v;
            return Double.TryParse(s, NumberStyles.Float, Invariant, out v) && Math.Abs(v) < 1e100 ? v : Double.NaN;
        }

        static char NormalizeDigit(char c)
        {
            if (c >= '۰' && c <= '۹') return (char)('0' + c - '۰');
            if (c >= '٠' && c <= '٩') return (char)('0' + c - '٠');
            return c == '٫' ? '.' : c;
        }

        public static bool IsDate(string s)
        {
            DateTime d;
            return s.Length >= 10 && (s.Length == 10 || s[10] == 'T' || s[10] == ' ')
                && DateTime.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", Invariant, DateTimeStyles.None, out d)
                && DateTime.TryParse(s, Invariant, DateTimeStyles.None, out d);
        }

        public static string FormatNumber(double n)
        {
            if (Double.IsNaN(n) || Double.IsInfinity(n)) return "—";
            var format = Math.Abs(n) > 0 && Math.Abs(n) < .001 ? "0.##E+0" : "#,0.###";
            return n.ToString(format, Invariant);
        }

        // Length prefixes distinguish null cells, empty text and embedded delimiters.
        public static string RecordKey(string[] r)
        {
            return String.Concat(r.Select(s => s == null ? "-:" : s.Length + ":" + s));
        }

        public Dataset(string file, string[] headers, List<string[]> rows)
        {
            FileName = file;
            Headers = headers;
            Rows = rows;
            Profiles = headers.Select((h, i) => new ColumnProfile(i, h, rows)).ToList();
            NumericColumns = Profiles.Where(c => c.Numeric).ToList();
            Missing = Profiles.Sum(c => c.Missing);
            Outliers = Profiles.Sum(c => c.Outliers);
            Duplicates = rows.Count - rows.Select(RecordKey).Distinct().Count();
        }

        public static Dataset FromRows(string name, List<string[]> raw)
        {
            raw = raw.Where(r => r.Any(s => !String.IsNullOrWhiteSpace(s))).ToList();
            if (raw.Count < 2)
                throw new InvalidDataException("A header and at least one data row are required.");
            int w = raw[0].Length;
            if (w > 100 || raw.Count > 50001 || (long)w * (raw.Count - 1) > 500000)
                throw new InvalidDataException("Limit your data to 50,000 rows, 100 columns and 500,000 cells.");
            var names = new HashSet<string>();
            var h = new string[w];
            for (int j = 0; j < w; j++)
            {
                string root = String.IsNullOrWhiteSpace(raw[0][j]) ? "Column " + (j + 1) : raw[0][j].Trim();
                int n = 2;
                string col = root;
                while (!names.Add(col))
                    col = root + " (" + (n++) + ")";
                h[j] = col;
            }

            var rows = new List<string[]>();
            foreach (var r in raw.Skip(1))
            {
                if (r.Skip(w).Any(s => !String.IsNullOrWhiteSpace(s)))
                    throw new InvalidDataException("A row has more cells than the header. Check delimiters or missing column names.");
                var row = new string[w];
                for (int j = 0; j < Math.Min(w, r.Length); j++)
                    row[j] = String.IsNullOrWhiteSpace(r[j]) ? null : r[j].Trim();
                rows.Add(row);
            }

            return new Dataset(name, h, rows);
        }

        public Dataset Clean(MissingValueAction missingValues, OutlierAction outliers, bool removeDuplicates)
        {
            // The input stays unchanged: each accepted row is copied before imputation.
            var cleanedRows = new List<string[]>();
            var seen = new HashSet<string>();
            foreach (var raw in Rows)
            {
                if (missingValues == MissingValueAction.RemoveRows && raw.Contains(null))
                    continue;
                var r = (string[])raw.Clone();
                if (missingValues == MissingValueAction.FillWithMedianOrMode)
                    foreach (var c in Profiles)
                        if (r[c.Index] == null && c.Counts.Count > 0)
                            r[c.Index] = c.Numeric ? c.Median.ToString("R", Invariant) : c.Counts[0].Key;
                if (outliers == OutlierAction.RemoveRows && NumericColumns.Any(c => c.IsOutlier(r[c.Index])))
                    continue;
                if (outliers == OutlierAction.CapAtFences)
                    foreach (var c in NumericColumns)
                        if (c.IsOutlier(r[c.Index]))
                            r[c.Index] = Math.Max(c.Low, Math.Min(c.High, ParseNumber(r[c.Index]))).ToString("R", Invariant);
                if (!removeDuplicates || seen.Add(RecordKey(r)))
                    cleanedRows.Add(r);
            }

            return new Dataset(FileName, Headers, cleanedRows);
        }

        public double Correlation(int a, int b, out int n)
        {
            // Update centered sums online, using only complete pairs.
            n = 0;
            double x = 0, y = 0, xx = 0, yy = 0, xy = 0;
            foreach (var row in Rows)
            {
                if (row[a] == null || row[b] == null)
                    continue;
                double va = ParseNumber(row[a]), vb = ParseNumber(row[b]), dx = va - x, dy = vb - y;
                n++;
                x += dx / n;
                y += dy / n;
                xx += dx * (va - x);
                yy += dy * (vb - y);
                xy += dx * (vb - y);
            }

            return xx <= 0 || yy <= 0 ? Double.NaN : Math.Max(-1, Math.Min(1, xy / Math.Sqrt(xx) / Math.Sqrt(yy)));
        }
    }
}
