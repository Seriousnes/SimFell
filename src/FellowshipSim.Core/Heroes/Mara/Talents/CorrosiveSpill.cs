using FellowshipSim.Core.Heroes.Mara.Abilities;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Heroes.Mara.Talents;

public partial class CorrosiveSpill : Talent
{
    public const int DamageEffectId = 2310;
    public static readonly ProcKey ProcKey = ProcKey.Of("corrosive_spill");

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var mara = (Mara)hero;
        var roll = new ControlledRandomBool();
        hero.FightBegun += _ => roll.Reset();
        var spill = new Spill(mara);
        mara.PoisonDamageIds.Add(spill.DamageLogId);
        hero.FightBegun += spill.BeginFight;
        hero.OnResourceSpent += (resource, amount, _) =>
        {
            if (resource != Mara.ComboPoints || mara.SimContext is not { } ctx) return;
            for (var i = 0; i < (int)amount; i++)
            {
                if (!roll.Roll(ctx, ProcKey, Tuned.Chance)) continue;
                spill.AddArea(ctx);
                return;
            }
        };
    }

    private sealed class Spill : MaraAbility
    {
        private readonly Dictionary<EnemyTarget, PeriodicEffect> _effects = new();
        private readonly Tuning _tuning;
        private int _areas;
        private ScheduledEvent? _nextEntry;

        public Spill(Mara owner) : base(owner, LogIds.Effect(DamageEffectId), TalentName)
        {
            _tuning = Tunings.Of<Tuning>();
            BaseCoefficient = _tuning.DebuffAgilityCoefficient;
            HasCreepingDeath = true;
        }

        public void BeginFight(SimulationContext ctx)
        {
            _effects.Clear();
            _areas = 0;
            _nextEntry = null;
            ctx.EnemySpawned += _ =>
            {
                if (_areas > 0) ctx.ScheduleAt(ctx.CurrentTime, LetIn, TalentName);
            };
            ctx.EnemyDemising += Leave;
        }

        public void AddArea(SimulationContext ctx)
        {
            _areas++;
            ctx.ScheduleAt(ctx.EffectStart + SimTime.FromSeconds(_tuning.TalentDuration), RemoveArea, TalentName);
            LetIn(ctx);
        }

        private List<EnemyTarget> Outside(SimulationContext ctx) => ctx.ActiveEnemies.Where(e => !_effects.ContainsKey(e)).ToList();

        private void LetIn(SimulationContext ctx)
        {
            if (_areas == 0) return;
            var outside = Outside(ctx);
            if (outside.Count == 0) return;
            foreach (var enemy in ctx.Outcomes.SelectApplicationTargets(DamageLogId, outside, ctx)) Enter(ctx, enemy);
            if (Outside(ctx).Count > 0) AwaitEntry(ctx);
        }

        private void AwaitEntry(SimulationContext ctx)
        {
            if (_nextEntry is { IsPending: true }) return;
            _nextEntry = ctx.ScheduleAt(ctx.CurrentTime + SimTime.FromSeconds(PeriodicEffect.ServerFrameSeconds), LetIn, TalentName);
        }

        private void Tick(SimulationContext ctx, EnemyTarget enemy)
        {
            if (ctx.Outcomes.SelectApplicationTargets(DamageLogId, [enemy], ctx).Count > 0)
            {
                DealDamage(ctx, enemy);
                return;
            }
            Leave(ctx, enemy);
            AwaitEntry(ctx);
        }

        private void RemoveArea(SimulationContext ctx)
        {
            if (--_areas > 0) return;
            foreach (var enemy in _effects.Keys.ToList()) Leave(ctx, enemy);
        }

        private void Enter(SimulationContext ctx, EnemyTarget enemy)
        {
            if (enemy.IsSleeping || _effects.ContainsKey(enemy)) return;
            var effect = PeriodicEffect.BeginHasted(ctx, Owner, TalentName, double.PositiveInfinity, _tuning.DebuffTickInterval, tickOnStart: true,
                partialFinalTick: false, onTick: (c, _) => Tick(c, enemy), damageLogId: DamageLogId, target: enemy,
                tickHaste: GamePeriodicEffects.HasteByEffect[DamageEffectId]);
            if (enemy.IsSleeping) effect.Stop(ctx);
            else _effects[enemy] = effect;
        }

        private void Leave(SimulationContext ctx, EnemyTarget enemy)
        {
            if (_effects.Remove(enemy, out var effect)) effect.Stop(ctx);
        }

        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
