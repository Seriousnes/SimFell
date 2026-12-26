using System.Globalization;

namespace FellowshipSim.Engine.Ranking;

public readonly record struct GainScale(double MostGain, double MostLoss)
{
    private const string BetterColor = "--better";

    private const string BestColor = "--best";

    private const string WorseColor = "--worse";

    private const string WorstColor = "--worst";

    public static GainScale Of(IEnumerable<RankGain> gains)
    {
        var clear = gains.Where(g => g.Verdict != 0).Select(g => g.Percent).Append(0).ToList();
        return new GainScale(clear.Max(), -clear.Min());
    }

    public string? StyleOf(RankGain gain) => gain.Verdict switch
    {
        > 0 => Blend(BetterColor, BestColor, gain.Percent / MostGain),
        < 0 => Blend(WorseColor, WorstColor, -gain.Percent / MostLoss),
        _ => null,
    };

    private static string Blend(string least, string most, double share) =>
        $"color: color-mix(in oklch, var({least}), var({most}) {Math.Min(share, 1).ToString("0.#%", CultureInfo.InvariantCulture)})";
}
