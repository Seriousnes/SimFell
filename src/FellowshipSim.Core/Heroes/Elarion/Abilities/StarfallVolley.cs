namespace FellowshipSim.Core.Heroes.Elarion.Abilities;

public partial class StarfallVolley : ElarionAbility
{
    public const double VisualDelayPeriods = 0.2;

    public static readonly ProcKey ArrowProcKey = ProcKey.Of("starfall_volley_arrow");

    public double ExtraDurationSeconds { get; set; }

    public double MainTargetMultiplier { get; set; } = 1.0;

    public event Action<SimulationContext>? VolleyBegan;

    public event Action<SimulationContext>? VolleyEnded;

    private readonly List<Volley> _volleys = new();

    public StarfallVolley(Elarion owner) : base(owner, AbilityId, AbilityName, AbilityCategory)
    {
        var tuned = Tunings.Of<Tuning>();
        TargetedOffensive = true;
        BaseCoefficient = tuned.AgilityCoefficient;
        FocusCost = tuned.Cost;
        SetCooldown(AbilityCooldown);
        AoeTargetThreshold = tuned.TargetCountThreshold;
    }

    public int ActiveCount => _volleys.Count;

    public void Extend(SimulationContext ctx, double seconds)
    {
        foreach (var volley in _volleys)
        {
            volley.End += SimTime.FromSeconds(seconds);
            volley.Ending?.Cancel();
            ScheduleEnd(ctx, volley);
        }
    }

    public override void Execute(SimulationContext ctx, EnemyTarget target)
    {
        TriggerCooldown(ctx);
        Pay(ctx, CostAt(ctx.CurrentTime));
        var volley = new Volley(target, ctx.CurrentTime, ctx.CurrentTime + SimTime.FromSeconds(Tuned.AbilityDuration + ExtraDurationSeconds),
            Tuned.AbilityPeriod / (1.0 + Owner.GetHaste(ctx.CurrentTime)));
        _volleys.Add(volley);
        VolleyBegan?.Invoke(ctx);
        ScheduleEnd(ctx, volley);
        StartPeriod(ctx, volley);
    }

    private void ScheduleEnd(SimulationContext ctx, Volley volley) => volley.Ending = ctx.ScheduleAt(volley.End, c => EndVolley(c, volley), Name);

    private void EndVolley(SimulationContext ctx, Volley volley)
    {
        volley.Timer?.Cancel();
        _volleys.Remove(volley);
        VolleyEnded?.Invoke(ctx);
    }

    private void StartPeriod(SimulationContext ctx, Volley volley)
    {
        volley.PeriodsStarted++;
        volley.Timer = ctx.ScheduleAt(volley.Start + SimTime.FromSeconds(volley.PeriodsStarted * volley.PeriodSeconds), c => StartPeriod(c, volley), Name);
        var remaining = (volley.End - ctx.CurrentTime).TotalSeconds;
        if (remaining <= 0) return;
        var latest = Math.Min(volley.PeriodSeconds, remaining);
        var earliest = volley.HasLanded ? 0.0 : Math.Min(Tuned.VisualDelayPeriods * volley.PeriodSeconds, latest);
        var enemies = ctx.ActiveEnemies;
        var inside = new List<EnemyTarget>(enemies.Count);
        for (var i = 0; i < enemies.Count; i++)
        {
            if (ctx.Outcomes.RollProc(ArrowProcKey, 1.0, ctx, enemies[i])) inside.Add(enemies[i]);
        }
        foreach (var enemy in inside)
        {
            var delay = earliest + ctx.Outcomes.RollDelay(latest - earliest, ctx);
            ctx.Schedule(SimTime.FromSeconds(delay), c => Strike(c, volley, enemy, inside), Name);
        }
    }

    private void Strike(SimulationContext ctx, Volley volley, EnemyTarget enemy, List<EnemyTarget> inside)
    {
        if (enemy.IsSleeping) return;
        volley.HasLanded = true;
        var count = inside.Count(other => !other.IsSleeping);
        var falloff = count > Tuned.TargetCountThreshold ? Math.Sqrt((double)Tuned.TargetCountThreshold / count) : 1.0;
        DealDamage(ctx, enemy, damageMultiplier: falloff * (enemy == volley.Target ? MainTargetMultiplier : 1.0));
    }

    public override void ResetState() => _volleys.Clear();

    private sealed class Volley(EnemyTarget target, SimTime start, SimTime end, double periodSeconds)
    {
        public EnemyTarget Target { get; } = target;
        public SimTime Start { get; } = start;
        public SimTime End { get; set; } = end;
        public double PeriodSeconds { get; } = periodSeconds;
        public int PeriodsStarted { get; set; }
        public bool HasLanded { get; set; }
        public ScheduledEvent? Timer { get; set; }
        public ScheduledEvent? Ending { get; set; }
    }
}
