namespace FellowshipSim.Core.Engine;

public sealed record DtpsReport(
    double Dtps,
    double Normal,
    double Absorbed,
    double Staggered,
    double Mitigated,
    double? MitigatedShare,
    double Ehrps,
    double? EhrpsMitigatedShare,
    double ActiveShare,
    double OthersAbsorbed,
    double SelfHealingDeducted,
    double? EhrpsStandardDeviation = null)
{
    public const double ActiveGapSeconds = 10.0;

    public static DtpsReport Of(in DtpsTotals totals, double seconds, double? ehrpsStandardDeviation = null)
    {
        var absorbed = totals.Absorbed - totals.Staggered;
        var total = totals.Amount + absorbed;
        var mitigated = totals.Mitigated + totals.Staggered - totals.SelfDamage;
        var required = totals.Amount + totals.OthersAbsorbed - totals.SelfHealingDeducted;
        return new DtpsReport(total / seconds, totals.Amount / seconds, absorbed / seconds, totals.Staggered / seconds, mitigated / seconds,
            ShareOf(mitigated, mitigated + total), required / seconds, ShareOf(mitigated, mitigated + required), totals.ActiveSeconds / seconds,
            totals.OthersAbsorbed / seconds, totals.SelfHealingDeducted / seconds, ehrpsStandardDeviation);
    }

    private static double? ShareOf(double part, double whole) => whole > 0 ? part / whole : null;
}
