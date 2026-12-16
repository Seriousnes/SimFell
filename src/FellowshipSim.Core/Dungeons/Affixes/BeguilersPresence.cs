namespace FellowshipSim.Core.Dungeons.Affixes;

public sealed partial class BeguilersPresence : DungeonAffix
{
    public override int Id => AffixId;
    public override string Name => AffixName;

    public const string BefuddleAbilityName = "Befuddle";

    public const string MirrorImageAbilityName = "Mirror Image";

    public const double IllusionEngagedShare = 25.0 / 40;

    public const double IllusionSeconds = 14.6;

    public const double CastGapSeconds = 1.0;

    public const double StoppedRecastSeconds = 4.0;

    public const double BefuddleStopShare = 31.0 / 55;

    public const double BefuddleStopSeconds = 1.2;

    public const double MirrorImageStopShare = 25.0 / 35;

    public const double MirrorImageStopSeconds = 1.9;

    public static readonly ProcKey EngagedKey = ProcKey.Of("beguilers_presence_engaged");

    public static readonly ProcKey BefuddleStopKey = ProcKey.Of("beguilers_presence_befuddle_stop");

    public static readonly ProcKey MirrorImageStopKey = ProcKey.Of("beguilers_presence_mirror_image_stop");

    public static readonly AuraDef WarpedSenses = AuraDef.Effect("Warped Senses", WarpedSensesEffectId, WarpedSensesDuration, int.MaxValue,
        StatModifier.More(StatType.DodgeChance, WarpedSensesDodgeChance),
        StatModifier.Increased(StatType.BlockChance, WarpedSensesBlockChance),
        StatModifier.Increased(StatType.ParryChance, WarpedSensesParryChance),
        StatModifier.Increased(StatType.CritChance, WarpedSensesCritChance));

    public static readonly AuraDef ClearMinded = AuraDef.Effect("Clear Minded", ClearMindedEffectId, ClearMindedDuration, ClearMindedMaxStacks,
        StatModifier.Add(StatType.Haste, ClearMindedHaste),
        StatModifier.Add(StatType.Expertise, ClearMindedExpertise),
        StatModifier.Add(StatType.CritChance, ClearMindedCritChance),
        StatModifier.Add(StatType.Spirit, ClearMindedSpirit));

    internal override void Begin(AffixRun run)
    {
        var ctx = run.Context;
        var trashCombats = run.Dungeon.RunOrder()?.Count(root => !run.Dungeon.RunMembers(root).Any(p => p.IsBoss)) ?? 0;
        var engaged = new HashSet<int>();
        for (var i = 0; i < Constants.MaxNumOfEnemies && engaged.Count < trashCombats; i++)
        {
            if (!ctx.Outcomes.RollProc(EngagedKey, IllusionEngagedShare, ctx)) continue;
            var combat = Math.Min(trashCombats - 1, (int)ctx.Outcomes.RollDelay(trashCombats, ctx));
            while (!engaged.Add(combat)) combat = (combat + 1) % trashCombats;
        }

        var illusions = new Dictionary<EnemyTarget, Illusion>(ReferenceEqualityComparer.Instance);
        var trashCombat = 0;
        var inCombat = false;
        run.CombatChanged += c =>
        {
            if (inCombat == run.InCombat) return;
            inCombat = run.InCombat;
            if (!inCombat || run.BossFight) return;
            if (engaged.Contains(trashCombat++)) c.Schedule(SimTime.Zero, Engage, "Beguiler's Presence: Illusion");
        };

        void Engage(SimulationContext engaging)
        {
            var forms = engaging.ActiveEnemies.Where(e => !e.IsBoss && !illusions.ContainsKey(e)).ToList();
            if (forms.Count == 0) return;
            var form = forms[Math.Min(forms.Count - 1, (int)engaging.Outcomes.RollDelay(forms.Count, engaging))];
            var spawn = new AffixSpawn(form.Name, UnscaledHealth(run, form) * Constants.MaxHealthMultiplier, IllusionSeconds, Priority: false,
                form.SpiritPointValue);
            if (run.Spawn(spawn) is { } enemy) illusions[enemy] = new Illusion(run, enemy, engaging);
        }

        void Demising(SimulationContext demising, EnemyTarget enemy)
        {
            if (!illusions.Remove(enemy, out var illusion)) return;
            illusion.End(demising);
            foreach (var member in demising.Party)
            {
                if (!member.Health.IsDead) member.Actor.Auras.Apply(ClearMinded, demising.CurrentTime);
            }
        }
        ctx.EnemyDemising += Demising;
        run.Ended += c =>
        {
            ctx.EnemyDemising -= Demising;
            foreach (var member in c.Party)
            {
                member.Actor.Auras.Remove(WarpedSenses, c.CurrentTime);
                member.Actor.Auras.Remove(ClearMinded, c.CurrentTime);
            }
        };
    }

    private readonly record struct PartyStop(ProcKey Key, double Share, double Seconds);

    private static readonly PartyStop BefuddleStop = new(BefuddleStopKey, BefuddleStopShare, BefuddleStopSeconds);

    private static readonly PartyStop MirrorImageStop = new(MirrorImageStopKey, MirrorImageStopShare, MirrorImageStopSeconds);

    private static double UnscaledHealth(AffixRun run, EnemyTarget enemy) =>
        enemy.MaxHealth / (run.Dungeon.HealthScale * run.Context.Composition.EnemyHealth);

    private sealed class Illusion
    {
        private readonly AffixRun _run;
        private readonly EnemyTarget _enemy;
        private readonly List<EnemyTarget> _images = [];
        private SimTime _mirrorImageReady;
        private ScheduledEvent? _next, _stop;

        public Illusion(AffixRun run, EnemyTarget enemy, SimulationContext ctx)
        {
            _run = run;
            _enemy = enemy;
            enemy.Interrupted += (c, _) => Stopped(c);
            DrawMirrorImageCooldown(ctx);
            Cast(ctx);
        }

        private void DrawMirrorImageCooldown(SimulationContext ctx) =>
            _mirrorImageReady = ctx.CurrentTime + SimTime.FromSeconds(Constants.MirrorImageMinCooldown
                + ctx.Outcomes.RollDelay(Constants.MirrorImageMaxCooldown - Constants.MirrorImageMinCooldown, ctx));

        private void Cast(SimulationContext ctx)
        {
            _next = null;
            if (_enemy.IsSleeping) return;
            var mirrorImage = ctx.CurrentTime >= _mirrorImageReady;
            if (mirrorImage) _enemy.BeginCast(ctx, MirrorImageAbilityName, MirrorImageCastTime, MirrorImageDone);
            else _enemy.BeginCast(ctx, BefuddleAbilityName, BefuddleCastTime, BefuddleDone);
            var stop = mirrorImage ? MirrorImageStop : BefuddleStop;
            if (!ctx.Outcomes.RollProc(stop.Key, stop.Share, ctx)) return;
            _stop = ctx.Schedule(SimTime.FromSeconds(stop.Seconds), c =>
            {
                _stop = null;
                if (_enemy.StopCastByParty(c)) Stopped(c);
            }, "Illusion cast stopped");
        }

        private void BefuddleDone(SimulationContext ctx)
        {
            _stop?.Cancel();
            _stop = null;
            foreach (var member in ctx.Party)
            {
                if (!member.Health.IsDead) member.Actor.Auras.Apply(WarpedSenses, ctx.CurrentTime);
            }
            _next = ctx.Schedule(SimTime.FromSeconds(CastGapSeconds), Cast, BefuddleAbilityName);
        }

        private void MirrorImageDone(SimulationContext ctx)
        {
            _stop?.Cancel();
            _stop = null;
            DrawMirrorImageCooldown(ctx);
            var others = ctx.ActiveEnemies.Where(e => e != _enemy && !e.IsBoss && !_images.Contains(e)).ToList();
            if (others.Count > 0)
            {
                var copied = others[Math.Min(others.Count - 1, (int)ctx.Outcomes.RollDelay(others.Count, ctx))];
                var seconds = Math.Max(0.0, (_enemy.DiesAt - ctx.CurrentTime).TotalSeconds);
                if (_run.Spawn(new AffixSpawn(copied.Name, UnscaledHealth(_run, copied), seconds, Priority: false, Spirit: 0)) is { } image)
                {
                    _images.Add(image);
                }
            }
            _next = ctx.Schedule(SimTime.FromSeconds(CastGapSeconds), Cast, MirrorImageAbilityName);
        }

        private void Stopped(SimulationContext ctx)
        {
            _stop?.Cancel();
            _stop = null;
            _next?.Cancel();
            _next = ctx.Schedule(SimTime.FromSeconds(StoppedRecastSeconds), Cast, "Illusion recast");
        }

        public void End(SimulationContext ctx)
        {
            _next?.Cancel();
            _stop?.Cancel();
            _enemy.StopCast();
            foreach (var image in _images) ctx.RemoveEnemy(image);
        }
    }
}
