using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DataLens
{
    internal static class ExcelWorkbook
    {
        static XDocument Read(ZipArchive z, string path)
        {
            var e = z.GetEntry(path);
            if (e == null || e.Length > 33554432)
                throw new InvalidDataException("Missing or oversized Excel part: " + path);
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 33554432
            };
            using (var f = e.Open())
            using (var xml = XmlReader.Create(f, settings))
                return XDocument.Load(xml);
        }

        static IEnumerable<XElement> Find(XContainer n, string tag)
        {
            return n.Descendants().Where(x => x.Name.LocalName == tag);
        }

        static string Text(XElement node)
        {
            return String.Concat(Find(node, "t").Select(t => t.Value));
        }

        public static Dataset Load(string file, Func<string[], int> choose)
        {
            using (var z = ZipFile.OpenRead(file))
            {
                var book = Read(z, "xl/workbook.xml");
                var rel = Find(Read(z, "xl/_rels/workbook.xml.rels"), "Relationship").Where(e => ((string)e.Attribute("Type") ?? "").EndsWith("/worksheet")).ToDictionary(e => (string)e.Attribute("Id"), e => (string)e.Attribute("Target"));
                var sheets = Find(book, "sheet").Select(s => new { Name = (string)s.Attribute("name"), Id = (string)s.Attributes().First(a => a.Name.LocalName == "id") }).Where(s => rel.ContainsKey(s.Id)).ToList();
                if (sheets.Count == 0)
                    throw new InvalidDataException("No worksheets found.");
                int index = sheets.Count == 1 ? 0 : choose(sheets.Select(s => s.Name).ToArray());
                if (index < 0)
                    return null;
                string path = rel[sheets[index].Id];
                var sheet = Read(z, path.StartsWith("/") ? path.Substring(1) : "xl/" + path);
                var strings = z.GetEntry("xl/sharedStrings.xml") == null ? new string[0] : Find(Read(z, "xl/sharedStrings.xml"), "si").Select(Text).ToArray();
                var dates = new HashSet<int>();
                bool offset = Find(book, "workbookPr").Any(e => new[] { "1", "true" }.Contains((string)e.Attribute("date1904")));
                if (z.GetEntry("xl/styles.xml") != null)
                {
                    var style = Read(z, "xl/styles.xml");
                    var formats = Find(style, "numFmt").Where(e => Regex.IsMatch(Regex.Replace((string)e.Attribute("formatCode") ?? "", "\"[^\"]*\"", ""), "[dy]", RegexOptions.IgnoreCase)).Select(e => (int)e.Attribute("numFmtId")).ToList();
                    int k = 0;
                    foreach (var xf in Find(style, "cellXfs").SelectMany(e => e.Elements()))
                    {
                        int id = (int?)xf.Attribute("numFmtId") ?? 0;
                        if (formats.Contains(id) || (id >= 14 && id <= 17) || id == 22)
                            dates.Add(k);
                        k++;
                    }
                }

                var raw = new List<string[]>();
                int cells = 0;
                foreach (var line in Find(sheet, "row"))
                {
                    var row = new List<string>();
                    foreach (var cell in line.Elements().Where(c => c.Name.LocalName == "c"))
                    {
                        string t = (string)cell.Attribute("t");
                        string value = t == "inlineStr" ? Text(cell) : (string)Find(cell, "v").FirstOrDefault();
                        if (t == "e" || String.IsNullOrEmpty(value))
                            continue;
                        int pos = 0;
                        foreach (var c in ((string)cell.Attribute("r") ?? "").TakeWhile(Char.IsLetter))
                            pos = checked(pos * 26 + c - 'A' + 1);
                        if (pos == 0)
                            pos = row.Count + 1;
                        if (pos > 100 || ++cells > 500100)
                            throw new InvalidDataException("Worksheet exceeds the size limit.");
                        if (t == "s")
                            value = strings[Int32.Parse(value)];
                        else if (t == "b")
                            value = value == "1" ? "True" : "False";
                        else if ((t == null || t == "n") && dates.Contains((int?)cell.Attribute("s") ?? 0))
                        {
                            double n = Dataset.ParseNumber(value);
                            var time = DateTime.FromOADate(n + (offset ? 1462 : n < 60 ? 1 : 0));
                            value = time.ToString(time.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", Dataset.Invariant);
                        }

                        while (row.Count < pos)
                            row.Add(null);
                        row[pos - 1] = value;
                    }

                    if (row.Count > 0)
                        raw.Add(row.ToArray());
                }

                return Dataset.FromRows(Path.GetFileName(file) + " · " + sheets[index].Name, raw);
            }
        }

        static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly XNamespace P = "http://schemas.openxmlformats.org/package/2006/relationships";
        static readonly XNamespace C = "http://schemas.openxmlformats.org/package/2006/content-types";
        static void Part(ZipArchive zip, string name, XElement xml)
        {
            using (var s = zip.CreateEntry(name).Open())
                xml.Save(s);
        }

        static XElement Sheet(List<object[]> values)
        {
            int width = values.Max(a => a.Length);
            var cols = new XElement(X + "cols");
            for (int i = 1; i <= width; i++)
                cols.Add(new XElement(X + "col", new XAttribute("min", i), new XAttribute("max", i), new XAttribute("customWidth", 1), new XAttribute("width", i <= 2 ? 32 : 17)));
            var body = new XElement(X + "sheetData");
            int line = 0;
            foreach (var r in values)
            {
                var row = new XElement(X + "row", new XAttribute("r", ++line));
                int j = 0;
                foreach (var value in r)
                {
                    var c = new XElement(X + "c", new XAttribute("r", ((char)('A' + j++)).ToString() + line));
                    if (value is int || value is double)
                    {
                        if (!Double.IsNaN(Convert.ToDouble(value)) && !Double.IsInfinity(Convert.ToDouble(value)))
                            c.Add(new XElement(X + "v", value));
                    }
                    else if (value != null)
                    {
                        string text = Regex.Replace(value.ToString(), @"[\x00-\x08\x0B\x0C\x0E-\x1F]", "");
                        c.Add(new XAttribute("t", "inlineStr"), new XElement(X + "is", new XElement(X + "t", text)));
                    }

                    row.Add(c);
                }

                body.Add(row);
            }

            return new XElement(X + "worksheet", new XElement(X + "sheetViews", new XElement(X + "sheetView", new XAttribute("workbookViewId", 0), new XElement(X + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"), new XAttribute("state", "frozen")))), cols, body);
        }

        public static void WriteReport(string path, Dataset data, ModelResult model)
        {
            var tabs = new Dictionary<string, List<object[]>>();
            tabs["Overview"] = new List<object[]>
            {
                new object[]
                {
                    "DataLens Desktop",
                    "Original dataset"
                },
                new object[]
                {
                    "File",
                    data.FileName
                },
                new object[]
                {
                    "Rows",
                    data.Rows.Count
                },
                new object[]
                {
                    "Columns",
                    data.Profiles.Count
                },
                new object[]
                {
                    "Duplicates",
                    data.Duplicates
                },
                new object[]
                {
                    "Missing cells",
                    data.Missing
                },
                new object[]
                {
                    "Outlier cells",
                    data.Outliers
                },
                new object[]
                {
                    "Outlier rule",
                    "1.5 × IQR"
                },
                new object[]
                {
                    "Correlation",
                    "First 20 numeric columns, complete pairs"
                }
            };
            var stats = tabs["Columns"] = new List<object[]>
            {
                new object[]
                {
                    "Column",
                    "Type",
                    "Distinct",
                    "Missing",
                    "Outliers",
                    "Min",
                    "Q1",
                    "Median",
                    "Q3",
                    "Max",
                    "Mean",
                    "Sample SD"
                }
            };
            foreach (var c in data.Profiles)
            {
                var r = new List<object>
                {
                    c.Name,
                    c.Kind,
                    c.Counts.Count,
                    c.Missing,
                    c.Outliers
                };
                if (c.Numeric)
                    r.AddRange(new object[] { c.Sorted.First(), c.Q1, c.Median, c.Q3, c.Sorted.Last(), c.Mean, c.StandardDeviation });
                stats.Add(r.ToArray());
            }

            var corr = tabs["Correlations"] = new List<object[]>
            {
                new object[]
                {
                    "Column A",
                    "Column B",
                    "Pearson r",
                    "Pairs"
                }
            };
            foreach (var a in data.NumericColumns.Take(20))
                foreach (var b in data.NumericColumns.Take(20).Where(b => b.Index > a.Index))
                {
                    int n;
                    double v = data.Correlation(a.Index, b.Index, out n);
                    corr.Add(new object[] { a.Name, b.Name, v, n });
                }

            if (model != null)
                tabs["Models"] = model.Report();
            using (var file = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                var types = new XElement(C + "Types", new XElement(C + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")), new XElement(C + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")), new XElement(C + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")));
                Part(zip, "_rels/.rels", new XElement(P + "Relationships", new XElement(P + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", R.NamespaceName + "/officeDocument"), new XAttribute("Target", "xl/workbook.xml"))));
                var rels = new XElement(P + "Relationships");
                var sheets = new XElement(X + "sheets");
                int i = 0;
                foreach (var tab in tabs)
                {
                    i++;
                    string loc = "worksheets/sheet" + i + ".xml";
                    types.Add(new XElement(C + "Override", new XAttribute("PartName", "/xl/" + loc), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
                    rels.Add(new XElement(P + "Relationship", new XAttribute("Id", "rId" + i), new XAttribute("Type", R.NamespaceName + "/worksheet"), new XAttribute("Target", loc)));
                    sheets.Add(new XElement(X + "sheet", new XAttribute("name", tab.Key), new XAttribute("sheetId", i), new XAttribute(R + "id", "rId" + i)));
                    Part(zip, "xl/" + loc, Sheet(tab.Value));
                }

                Part(zip, "[Content_Types].xml", types);
                Part(zip, "xl/_rels/workbook.xml.rels", rels);
                Part(zip, "xl/workbook.xml", new XElement(X + "workbook", new XAttribute(XNamespace.Xmlns + "r", R), sheets));
            }
        }
    }
}
