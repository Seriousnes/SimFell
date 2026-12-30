namespace FellowshipSim.Core.Heroes.Sylvie.Abilities;

public partial class Shroomsplosion : SylvieAbility
{
    public const int ExplosionEffectId = 1474;

    public Shroomsplosion(Sylvie owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.IntellectCoefficient;
        AoeTargetThreshold = tuned.TargetCountDamageScalingThreshold;
        DamageLogId = LogIds.Effect(ExplosionEffectId);
    }

    public event Action<SimulationContext, PartyMember?>? Exploded;

    public int MostSentToAlly { get; private set; }

    internal void TargetAllies(int most)
    {
        HealsAnAlly = true;
        MostSentToAlly = most;
    }

    public const double GrowthScale = 0.5;

    public static readonly int MostMatureShown = 999;

    public static readonly AuraDef Mature = AuraDef.Internal("Boomshrooms", 0, maxStacks: MostMatureShown);

    public void Bud(SimulationContext ctx, int count)
    {
        var growth = Tuned.GrowthDuration * Tuned.GrowthScale;
        var life = growth + Tuned.LifeTime;
        Sylvie.Garden.AddBoomshrooms(ctx.CurrentTime, count, growth, life);
        ctx.Schedule(SimTime.FromSeconds(growth), ShowMature, "Boomshrooms mature");
        ctx.Schedule(SimTime.FromSeconds(life), ShowMature, "Boomshrooms wither");
    }

    private void ShowMature(SimulationContext ctx)
    {
        var mature = Sylvie.Garden.MatureBoomshrooms(ctx.CurrentTime);
        if (mature > 0) Owner.Auras.Apply(Mature, ctx.CurrentTime, setStacks: mature);
        else Owner.Auras.Remove(Mature, ctx.CurrentTime);
    }

    protected override bool CanCast(SimulationContext ctx, bool explain, out CastRefusal refusal)
    {
        if (Sylvie.Garden.MatureBoomshrooms(ctx.CurrentTime) == 0)
        {
            refusal = new(CastRefusalKind.Requirement, explain ? $"{Name} needs a mature Boomshroom" : null);
            return false;
        }
        return base.CanCast(ctx, explain, out refusal);
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        var member = HealsAnAlly ? Owner.CastMember : null;
        HealedAlly = member;
        var shrooms = Sylvie.Garden.TakeMatureBoomshrooms(ctx.CurrentTime, member != null ? MostSentToAlly : int.MaxValue);
        ShowMature(ctx);
        for (var i = 0; i < shrooms; i++)
        {
            void Explode(SimulationContext explodeContext)
            {
                if (explodeContext.ActiveEnemies.Count > 0) DealAoeDamage(explodeContext, explodeContext.ActiveEnemies);
                Exploded?.Invoke(explodeContext, member);
            }
            if (i == 0) Explode(ctx);
            else ctx.Schedule(SimTime.FromSeconds(i * Tuned.SendOutDelayBetweenMinion), Explode, AbilityName);
        }
    }
}
