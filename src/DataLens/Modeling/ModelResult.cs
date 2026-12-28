using System;
using System.Collections.Generic;
using System.Linq;

namespace DataLens
{
    internal class ModelResult
    {
        public bool IsClassification;
        public string Target, ImportanceModel;
        public int TrainingCount, TestCount, ExcludedCount;
        public List<ModelScore> Scores = new List<ModelScore>();
        public Dictionary<string, double> FeatureImportance = new Dictionary<string, double>();
        public List<string> SkippedFeatures = new List<string>();
        public string PrimaryMetric
        {
            get
            {
                return IsClassification ? "Accuracy" : "MAE";
            }
        }

        public string SecondaryMetric
        {
            get
            {
                return IsClassification ? "Macro F1" : "RMSE";
            }
        }

        public string ImportanceUnit
        {
            get
            {
                return IsClassification ? "Accuracy drop (pp)" : "MAE increase";
            }
        }

        public List<object[]> Report()
        {
            var rows = new List<object[]>
            {
                new object[]
                {
                    "Target",
                    Target
                },
                new object[]
                {
                    "Task",
                    IsClassification ? "Classification" : "Regression"
                },
                new object[]
                {
                    "Seed",
                    42
                },
                new object[]
                {
                    "Train",
                    TrainingCount
                },
                new object[]
                {
                    "Test",
                    TestCount
                },
                new object[]
                {
                    "Excluded",
                    ExcludedCount
                },
                new object[]
                {
                    "Skipped features",
                    String.Join(", ", SkippedFeatures)
                },
                new object[]
                {
                    "Model",
                    PrimaryMetric,
                    SecondaryMetric
                }
            };
            foreach (var m in Scores)
                rows.Add(new object[] { m.Name, m.PrimaryScore, m.SecondaryScore });
            rows.Add(new object[] { "Feature", ImportanceUnit, ImportanceModel });
            foreach (var pair in FeatureImportance.OrderByDescending(e => e.Value))
                rows.Add(new object[] { pair.Key, pair.Value });
            return rows;
        }
    }
}
