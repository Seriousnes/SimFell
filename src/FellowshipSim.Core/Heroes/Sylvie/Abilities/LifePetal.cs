namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

public partial class LifePetal : SylvieAbility
{
    public const int Boomshrooms = 2;

    public const double LifespanPadSeconds = 0.5;

    public const double LeastElapsedShare = 0.01;

    private readonly record struct Petal(SimTime Sprouted, bool RandomAmongTied);

    private readonly List<Petal> _petals = new();

    public event Action<SimulationContext>? Withered;

    public LifePetal(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        ManaCost = Tunings.Of<Tuning>().AbilityCost;
        SetCooldown(AbilityCooldown, AbilityCharges);
        ChargesRechargeWithHaste = true;
    }

    public int Alive => _petals.Count;

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        PayMana(ctx);
        TriggerCooldown(ctx);
        Sprout(ctx, randomAmongTied: true);
    }

    public void Sprout(SimulationContext ctx, bool randomAmongTied)
    {
        var petal = new Petal(ctx.CurrentTime, randomAmongTied);
        _petals.Add(petal);
        var haste = 1.0 + Owner.GetHaste(petal.Sprouted);
        var lifespan = Tuned.LifeTime + Tuned.LifespanPadSeconds / haste;
        PeriodicEffect.Begin(ctx, Name, lifespan, Tuned.HealHealPeriod / haste, tickOnStart: false,
            partialFinalTick: false, onTick: (c, _) => Tick(c, petal, 1.0),
            onEnd: (c, _) => Wither(c, petal));
    }

    public void ExtraTick(SimulationContext ctx, double power)
    {
        for (var i = 0; i < _petals.Count; i++) Tick(ctx, _petals[i], power);
    }

    public double Wane(double elapsedSeconds)
    {
        var elapsedShare = Tuned.LifeTime > 0 ? Math.Min(1.0, Math.Max(Tuned.LeastElapsedShare, elapsedSeconds / Tuned.LifeTime)) : 1.0;
        return 1.0 + (Tuned.LowestPossibleHealScale - 1.0) * elapsedShare;
    }

    private void Tick(SimulationContext ctx, Petal petal, double power)
    {
        var member = HealedMember(ctx, petal);
        if (member != null) Heal(ctx, member, Tuned.HealIntellectCoefficient * Wane((ctx.CurrentTime - petal.Sprouted).TotalSeconds) * power);
    }

    private PartyMember? HealedMember(SimulationContext ctx, Petal petal)
    {
        if (Owner.FollowsLog && ctx.Outcomes.SelectMembers(HealLogId, ctx.Party, 1, ctx) is [var logged, ..]) return logged;
        if (PartyTargets.LeastHealth(ctx) is not { } least) return null;
        if (!petal.RandomAmongTied) return least;
        var tied = ctx.Party.Where(member => !member.Health.IsDead && member.Health.Share <= least.Health.Share).ToList();
        return tied.Count == 1 ? least : MemberRolls.Select(ctx.PartyRng, tied, 1.0)[0];
    }

    private void Wither(SimulationContext ctx, Petal petal)
    {
        _petals.Remove(petal);
        Sylvie.Shroomsplosion.Bud(ctx, Tuned.Boomshrooms);
        Withered?.Invoke(ctx);
    }

    internal void ResetState() => _petals.Clear();
}
