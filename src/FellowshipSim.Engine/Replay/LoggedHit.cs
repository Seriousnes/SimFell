using FellowshipSim.Core.Domain;

namespace FellowshipSim.Engine.Replay;

internal readonly record struct LoggedHit(double Time, int Target, DamageTakenClass Class, bool Avoided, double Counted, double Amount, double Absorbed,
    double AbsorbLeft, bool Immune)
{
    public double BeforeAbsorbs => Avoided || Immune ? 0 : HealthLost + Absorbed;

    public double HealthLost => Avoided || Immune ? 0 : HealthLostOf(Amount, Absorbed, AbsorbLeft);

    public static double HealthLostOf(double amount, double absorbed, double absorbLeft) =>
        absorbLeft > 0 ? 0 : Math.Max(amount - absorbed, 0);
}
