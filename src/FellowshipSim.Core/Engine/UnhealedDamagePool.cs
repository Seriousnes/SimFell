namespace FellowshipSim.Core.Engine;

public sealed class UnhealedDamagePool
{
    public double Unhealed { get; private set; }

    public void Lose(double amount)
    {
        if (amount > 0) Unhealed += amount;
    }

    public double Heal(double effective, bool own, bool full)
    {
        var used = Math.Min(Math.Max(0.0, effective), Unhealed);
        Unhealed = full ? 0.0 : Unhealed - used;
        return own ? used : 0.0;
    }

    public void Clear() => Unhealed = 0.0;
}
