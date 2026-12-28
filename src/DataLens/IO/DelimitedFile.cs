using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace DataLens
{
    internal static class DelimitedFile
    {
        public static Dataset Read(string name, string text)
        {
            text = text.TrimStart('\ufeff');
            string first = new StringReader(text).ReadLine() ?? "";
            var separators = new[]
            {
                ',',
                '\t',
                ';',
                '|'
            };
            var score = new int[4];
            bool quote = false;
            foreach (char x in first)
            {
                if (x == '"')
                    quote = !quote;
                int index = Array.IndexOf(separators, x);
                if (index >= 0 && !quote)
                    score[index]++;
            }

            char sep = separators[Array.IndexOf(score, score.Max())];
            var rows = new List<string[]>();
            var row = new List<string>();
            var value = new StringBuilder();
            quote = false;
            int cells = 0;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i == text.Length ? '\n' : text[i];
                if (quote)
                {
                    if (c != '"')
                        value.Append(c);
                    else if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                        quote = false;
                }
                else if (c == '"' && value.Length == 0)
                    quote = true;
                else if (c == sep || c == '\r' || c == '\n')
                {
                    if (++cells > 500101 || row.Count >= 100)
                        throw new InvalidDataException("Too many cells or columns.");
                    row.Add(value.ToString());
                    value.Clear();
                    if (c != sep)
                    {
                        if (row.Any(v => v.Length != 0))
                            rows.Add(row.ToArray());
                        row.Clear();
                        if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                            i++;
                    }
                }
                else
                    value.Append(c);
            }

            if (quote)
                throw new InvalidDataException("Unclosed quotation mark in CSV.");
            return Dataset.FromRows(name, rows);
        }

        public static Dataset LoadSample()
        {
            using (var sr = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("sample.csv")))
                return Read("Retail orders", sr.ReadToEnd());
        }

        public static string EscapeCell(string v)
        {
            string s = v ?? "";
            if (s.Length > 0 && "=+-@".Contains(s[0]) && Double.IsNaN(Dataset.ParseNumber(s)))
                s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        public static void Write(Dataset dataset, string path)
        {
            using (var f = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                f.WriteLine(String.Join(",", dataset.Headers.Select(EscapeCell)));
                foreach (var r in dataset.Rows)
                    f.WriteLine(String.Join(",", r.Select(EscapeCell)));
            }
        }
    }
}
