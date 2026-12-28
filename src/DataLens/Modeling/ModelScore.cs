using System;

namespace DataLens
{
    internal class ModelScore
    {
        public string Name;
        public double PrimaryScore, SecondaryScore;
        public Func<double[], double> Predict;
    }
}
