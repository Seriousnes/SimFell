namespace FellowshipSim.Engine.Ranking;

internal readonly record struct PairedDifference(double Mean, double Variance, int Fights)
{
    public double Error => Math.Sqrt(Variance / Fights);

    public double Margin => DpsMoments.ConfidenceZScore * Error;

    public static PairedDifference Of(RankFights row, RankFights worn) => Of(row, worn, worn);

    public static PairedDifference Of(RankFights row, RankFights against, RankFights worn)
    {
        var fights = Math.Min(row.Count, against.Count);
        var most = Math.Max(row.Count, against.Count);
        var left = row.Values[..fights];
        var right = against.Values[..fights];
        var shared = worn.Values[..fights];
        var (leftMean, rightMean, sharedMean) = (RankFights.MeanOf(left), RankFights.MeanOf(right), RankFights.MeanOf(shared));
        var (rowSquares, againstSquares, products) = (0.0, 0.0, 0.0);
        for (var i = 0; i < fights; i++)
        {
            var value = shared[i] - sharedMean;
            var (rowGain, againstGain) = (left[i] - leftMean - value, right[i] - rightMean - value);
            rowSquares += rowGain * rowGain;
            againstSquares += againstGain * againstGain;
            products += rowGain * againstGain;
        }
        var variance = (rowSquares * fights / row.Count + againstSquares * fights / against.Count - 2 * products * fights / most + worn.Variance) / fights;
        return new PairedDifference(GainOf(row, worn) - GainOf(against, worn), Math.Max(0, variance), fights);
    }

    public static double DeviationPercentOf(RankFights row, RankFights worn)
    {
        var fights = row.Count;
        var shared = worn.Values[..fights];
        var (rowMean, sharedMean) = (row.Mean, RankFights.MeanOf(shared));
        var squares = 0.0;
        for (var i = 0; i < fights; i++)
        {
            var difference = row.Values[i] - rowMean - (shared[i] - sharedMean);
            squares += difference * difference;
        }
        var mean = Math.Max(Math.Abs(sharedMean), worn.MarginFloorOver(fights));
        var variance = (squares + RankFights.VarianceOf(shared, sharedMean)) / fights;
        return mean > 0 ? Math.Sqrt(variance) / mean * Percentage.PerFraction : double.PositiveInfinity;
    }

    public static double GainOf(RankFights row, RankFights worn) => row.Mean - RankFights.MeanOf(worn.Values[..row.Count]);
}
