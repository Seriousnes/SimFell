namespace FellowshipSim.Core.Dungeons.Affixes;

public sealed partial class StormSurge : DungeonAffix
{
    public override int Id => AffixId;
    public override string Name => AffixName;

    public const string LightningStrikeName = "Lightning Strike";

    public const string StaticChargeName = "Static Charge";

    public const string EnvironmentName = "Environment";

    public const int EnvironmentActorId = -1;

    public const int LightningStrikeEffectId = 756;

    public const double FirstSpawnStrikeShare = 22.0 / 161;

    public const double LaterSpawnStrikeShare = 29.0 / 1933;

    public const double RepeatStrikeShare = 38.0 / 643;

    public static readonly int LightningSpawns = (int)Math.Round(AffixAbilityDuration / Constants.SpawnPeriod) + 1;

    public static readonly double StackSeconds = (double)AffixAbilityDuration / Constants.BuffMaxStacks;

    public static readonly TallyName LightningStrikeTally = TallyName.Of(LightningStrikeName);

    public static readonly ProcKey FirstSpawnStrikeKey = ProcKey.Of("storm_surge_first_spawn_strike");

    public static readonly ProcKey LaterSpawnStrikeKey = ProcKey.Of("storm_surge_later_spawn_strike");

    public static readonly ProcKey RepeatStrikeKey = ProcKey.Of("storm_surge_repeat_strike");

    public static readonly AuraDef StaticCharge = AuraDef.Effect(StaticChargeName, StaticChargeEffectId, StaticChargeDuration, StaticChargeMaxStacks)
        with { ExpiryRemovesOneStack = true };

    public static readonly CreatureAbilityHit LightningStrikeHit =
        WarlordBroggGameCreature.Abilities.SelectMany(s => s.Hits).First(h => h.EffectId == LightningStrikeEffectId);

    public override void ApplyToHero(Hero hero) => _ = new StaticChargeTicks(hero);

    internal override void Begin(AffixRun run)
    {
        var ticks = new StaticChargeTicks(run.Hero);
        var environment = new EnemyTarget(EnvironmentActorId, name: EnvironmentName);
        _ = new ModifierTimer(run, Constants.ActivationMinTimer, Constants.ActivationMaxTimer, paused: false, c => Storm(run, environment, c));
        run.Ended += c =>
        {
            foreach (var member in c.Party) member.Actor.Auras.Remove(StaticCharge, c.CurrentTime);
            ticks.Detach();
        };
    }

    private static void Storm(AffixRun run, EnemyTarget environment, SimulationContext ctx)
    {
        var struck = new HashSet<PartyMember>(ReferenceEqualityComparer.Instance);
        for (var stack = 1; stack <= Constants.BuffMaxStacks; stack++)
        {
            ctx.Schedule(SimTime.FromSeconds(stack * StackSeconds), c =>
            {
                foreach (var member in c.Party)
                {
                    if (!member.Health.IsDead) member.Actor.Auras.Apply(StaticCharge, c.CurrentTime);
                }
            }, StaticChargeName);
        }
        for (var spawn = 0; spawn < LightningSpawns; spawn++)
        {
            var first = spawn == 0;
            ctx.Schedule(SimTime.FromSeconds(spawn * Constants.SpawnPeriod + Constants.LightningActivationDelay),
                c => Strike(run, environment, c, struck, first), LightningStrikeName);
        }
    }

    private static void Strike(AffixRun run, EnemyTarget environment, SimulationContext ctx, HashSet<PartyMember> struck, bool first)
    {
        foreach (var member in ctx.Party)
        {
            if (member.Health.IsDead) continue;
            var again = struck.Contains(member);
            var key = again ? RepeatStrikeKey : first ? FirstSpawnStrikeKey : LaterSpawnStrikeKey;
            var share = again ? RepeatStrikeShare : first ? FirstSpawnStrikeShare : LaterSpawnStrikeShare;
            if (!ctx.Outcomes.RollProc(key, share, ctx)) continue;
            struck.Add(member);
            member.Actor.Auras.Remove(StaticCharge, ctx.CurrentTime);
            if (ctx.DamagePattern == null || run.Dungeon.Level is not { } level) continue;
            var preset = LightningStrikeHit.Preset;
            var raw = LightningStrikeHit.Coefficient.GetValueOrDefault() * WarlordBroggGameCreature.INTELLECT * level.Damage * ctx.Composition.EnemyPrimaryStat
                * ctx.Outcomes.RollIncomingSpread(LightningStrikeHit.Spread.GetValueOrDefault(), ctx);
            ctx.DealDamageTo(member, new IncomingHit(environment, AffixAbilityId, LightningStrikeName, raw, LightningStrikeHit.School ?? DamageSchool.Magic,
                preset?.Flags ?? EffectCalculationFlags.None, AbilityTallyName: LightningStrikeTally));
        }
    }

    private sealed class StaticChargeTicks
    {
        private readonly Hero _hero;
        private readonly Discharge _discharge;
        private ScheduledEvent? _tick;

        public StaticChargeTicks(Hero hero)
        {
            _hero = hero;
            _discharge = new Discharge(hero);
            hero.Auras.OnGained += Gained;
            hero.Auras.OnRemoved += Removed;
        }

        public void Detach()
        {
            _hero.Auras.OnGained -= Gained;
            _hero.Auras.OnRemoved -= Removed;
            _tick?.Cancel();
            _tick = null;
        }

        private void Gained(Aura aura, int before, SimTime now)
        {
            if (aura.LogId != StaticCharge.LogId || aura.Stacks <= before || _hero.SimContext is not { } ctx) return;
            _tick?.Cancel();
            _tick = ctx.Schedule(SimTime.FromSeconds(StaticChargePeriod), Tick, StaticChargeName);
        }

        private void Removed(Aura aura, SimTime now)
        {
            if (aura.LogId != StaticCharge.LogId) return;
            _tick?.Cancel();
            _tick = null;
        }

        private void Tick(SimulationContext ctx)
        {
            _tick = null;
            var stacks = _hero.Auras.Active(ctx.CurrentTime).Where(a => a.LogId == StaticCharge.LogId).Sum(a => a.Stacks);
            if (stacks == 0) return;
            _discharge.Strike(ctx, stacks);
            _tick = ctx.Schedule(SimTime.FromSeconds(StaticChargePeriod), Tick, StaticChargeName);
        }
    }

    private sealed class Discharge : Ability
    {
        public Discharge(Hero owner) : base(owner, StaticChargeAbilityId, StaticChargeName)
        {
            BaseCoefficient = Constants.StaticChargeDamageCoefficient;
        }

        public void Strike(SimulationContext ctx, int stacks)
        {
            var candidates = ctx.ActiveEnemies;
            if (candidates.Count == 0) return;
            var targets = ctx.Outcomes.SelectTargets(DamageLogId, candidates, ctx).ToList();
            while (targets.Count > Constants.StaticChargeMaxTargetsPerTick)
            {
                if (ctx.Outcomes.ChooseTarget(DamageLogId, targets, ctx) is not { } left) break;
                targets.Remove(left);
            }
            var inRange = targets.Count < Constants.StaticChargeMaxTargetsPerTick ? targets.Count : candidates.Count;
            var falloff = inRange > Constants.StaticChargeTargetScalingThreshold ? Math.Sqrt((double)Constants.StaticChargeTargetScalingThreshold / inRange) : 1.0;
            BaseCoefficient = Constants.StaticChargeDamageCoefficient + Constants.StaticChargeStackDamageBonusCoefficient * stacks;
            foreach (var target in targets) DealDamage(ctx, target, falloff);
        }

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
