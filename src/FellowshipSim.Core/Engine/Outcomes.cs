using System.Numerics;

namespace FellowshipSim.Core.Engine;

public readonly record struct HitRequest(
    Hero Source,
    EnemyTarget? Target,
    int AbilityId,
    string AbilityName,
    double BaseDamage,
    bool CanCrit,
    double CritChance,
    double CritMultiplier,
    SimTime Time,
    double TickFraction = 1.0,
    bool? ForcedCrit = null);

public readonly record struct TickRequest(
    Hero Source,
    EnemyTarget? Target,
    int DamageLogId,
    string Name,
    SimTime Scheduled,
    double Fraction);

public readonly record struct EffectDurationRequest(
    Hero Source,
    EnemyTarget Target,
    int EffectLogId,
    double MinSeconds,
    double MaxSeconds);

public readonly record struct HitOutcome(bool IsCrit, SimTime LandingDelay = default, double Spread = 1.0, object? Token = null, bool Missed = false);

public interface IOutcomeSource
{
    bool RollProc(ProcKey procKey, double chance, SimulationContext ctx, EnemyTarget? target = null);

    IReadOnlyList<EnemyTarget> SelectTargets(int damageLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx);

    EnemyTarget? ChooseTarget(int damageLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx, EnemyTarget? preferred = null);

    IReadOnlyList<EnemyTarget> SelectApplicationTargets(int effectLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) =>
        candidates;

    HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx);

    double Land(in HitRequest landed, HitOutcome outcome, SimulationContext ctx);

    SimTime TickAt(in TickRequest tick, SimulationContext ctx);

    double RollDuration(in EffectDurationRequest application, SimulationContext ctx);

    double RollDelay(double maxSeconds, SimulationContext ctx);

    void HitFinished(SimulationContext ctx);

    SimTime ReactionDelay(ReactionHold hold, ReactionDelays reactions, SimulationContext ctx);

    double LoggedHitAmount(int damageLogId, EnemyTarget target, SimulationContext ctx);

    IncomingHitOutcome ResolveIncomingHit(in IncomingHit hit, PartyMember member, in IncomingHitChances chances, SimulationContext ctx);

    double RollIncomingSpread(double spread, SimulationContext ctx);

    HealOutcome ResolveHeal(in HealRequest heal, SimulationContext ctx);

    bool RollAbsorbCrit(Absorb absorb, double chance, SimulationContext ctx);

    double RollDeathPrevention(double lowest, double highest, SimulationContext ctx) => lowest + (ctx.PartyRng.NextDouble() * (highest - lowest));

    IReadOnlyList<PartyMember> SelectMembers(int healLogId, IReadOnlyList<PartyMember> candidates, double members, SimulationContext ctx) =>
        MemberRolls.Select(ctx.PartyRng, candidates, members);
}

public class RandomOutcomeSource : IOutcomeSource
{
    public const double DamageSpread = 0.10;

    private readonly SimulationRng _rng;

    public RandomOutcomeSource(SimulationRng rng)
    {
        _rng = rng;
    }

    protected virtual SimulationRng Rolls(RollKind kind, long id) => _rng;

    protected virtual SimulationRng PartyRolls(RollKind kind, long id, SimulationContext ctx) => ctx.PartyRng;

    public virtual bool RollProc(ProcKey procKey, double chance, SimulationContext ctx, EnemyTarget? target = null) => _rng.Roll(chance);

    public virtual IReadOnlyList<EnemyTarget> SelectTargets(int damageLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) => candidates;

    public virtual IReadOnlyList<EnemyTarget> SelectApplicationTargets(int effectLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx) =>
        candidates;

    public virtual EnemyTarget? ChooseTarget(int damageLogId, IReadOnlyList<EnemyTarget> candidates, SimulationContext ctx, EnemyTarget? preferred = null) =>
        preferred ?? (candidates.Count == 0 ? null : candidates[(int)(Rolls(RollKind.Target, damageLogId).NextDouble() * candidates.Count) % candidates.Count]);

    public virtual HitOutcome ResolveHit(in HitRequest hit, SimulationContext ctx)
    {
        if (hit.Target is { IsSleeping: true } left
            && !(left.HasDied && ctx.CurrentPeriodicEffect is { TicksAfterTargetDies: true } effect
                 && effect.DamageLogId == hit.AbilityId && effect.Target == left))
        {
            return new HitOutcome(false, Missed: true);
        }
        if (hit.ForcedCrit is { } forced) return new HitOutcome(forced);
        var rolls = Rolls(RollKind.Hit, hit.AbilityId);
        var isCrit = hit.CanCrit && rolls.Roll(hit.CritChance);
        var spread = (1.0 - DamageSpread) + (rolls.NextDouble() * 2.0 * DamageSpread);
        return new HitOutcome(isCrit, SimTime.Zero, spread);
    }

    public double Land(in HitRequest landed, HitOutcome outcome, SimulationContext ctx)
    {
        if (landed.ForcedCrit.HasValue) return landed.BaseDamage * (outcome.IsCrit ? landed.CritMultiplier : 1.0);
        return landed.BaseDamage * ((outcome.IsCrit ? landed.CritMultiplier : 1.0) * outcome.Spread);
    }

    public SimTime TickAt(in TickRequest tick, SimulationContext ctx) => tick.Scheduled;

    public double RollDuration(in EffectDurationRequest application, SimulationContext ctx) =>
        application.MinSeconds + (Rolls(RollKind.Duration, application.EffectLogId).NextDouble() * (application.MaxSeconds - application.MinSeconds));

    public double RollDelay(double maxSeconds, SimulationContext ctx) => Rolls(RollKind.Delay, 0).NextDouble() * maxSeconds;

    public void HitFinished(SimulationContext ctx) { }

    public SimTime ReactionDelay(ReactionHold hold, ReactionDelays reactions, SimulationContext ctx)
    {
        var rolls = Rolls(RollKind.Reaction, (int)hold);
        return reactions.Delay(hold, rolls.NextDouble(), rolls.NextDouble());
    }

    public virtual double LoggedHitAmount(int damageLogId, EnemyTarget target, SimulationContext ctx) => 0.0;

    public IncomingHitOutcome ResolveIncomingHit(in IncomingHit hit, PartyMember member, in IncomingHitChances chances, SimulationContext ctx) =>
        IncomingRolls.Outcome(PartyRolls(RollKind.IncomingHit, 0, ctx), chances);

    public double RollIncomingSpread(double spread, SimulationContext ctx) => IncomingRolls.Spread(PartyRolls(RollKind.IncomingSpread, 0, ctx), spread);

    public HealOutcome ResolveHeal(in HealRequest heal, SimulationContext ctx) => HealRolls.Resolve(PartyRolls(RollKind.Heal, heal.AbilityId, ctx), heal);

    public bool RollAbsorbCrit(Absorb absorb, double chance, SimulationContext ctx) => chance > 0 && PartyRolls(RollKind.AbsorbCrit, absorb.EffectId, ctx).Roll(chance);

    public virtual IReadOnlyList<PartyMember> SelectMembers(int healLogId, IReadOnlyList<PartyMember> candidates, double members, SimulationContext ctx) =>
        MemberRolls.Select(PartyRolls(RollKind.Member, healLogId, ctx), candidates, members);
}

public sealed class SimulationRng
{
    public const int DefaultSeed = 42;

    public const int DoubleShift = 11;

    public const int DoubleMantissaBits = 53;

    public const double DoubleUnit = 1.0 / (1UL << DoubleMantissaBits);

    public const ulong SplitMixIncrement = 0x9E3779B97F4A7C15UL;

    public const ulong SplitMixFirstMultiplier = 0xBF58476D1CE4E5B9UL;

    public const ulong SplitMixSecondMultiplier = 0x94D049BB133111EBUL;

    public const int SplitMixFirstShift = 30;

    public const int SplitMixSecondShift = 27;

    public const int SplitMixFinalShift = 31;

    private const ulong ScrambleMultiplier = 5;

    private const int ScrambleRotation = 7;

    private const ulong ScrambleFinalMultiplier = 9;

    private const int StateShift = 17;

    private const int StateRotation = 45;

    private ulong _state0, _state1, _state2, _state3;

    public SimulationRng(int seed = DefaultSeed)
    {
        Seed(seed);
    }

    public SimulationRng(ulong seed)
    {
        Seed(seed);
    }

    public void Seed(int seed) => Seed((ulong)seed);

    public void Seed(ulong seed)
    {
        var state = seed;
        _state0 = SplitMix64(ref state);
        _state1 = SplitMix64(ref state);
        _state2 = SplitMix64(ref state);
        _state3 = SplitMix64(ref state);
    }

    public bool Roll(double chance) => NextDouble() < chance;

    public double NextDouble() => (NextUInt64() >> DoubleShift) * DoubleUnit;

    private ulong NextUInt64()
    {
        var result = BitOperations.RotateLeft(_state1 * ScrambleMultiplier, ScrambleRotation) * ScrambleFinalMultiplier;
        var shifted = _state1 << StateShift;
        _state2 ^= _state0;
        _state3 ^= _state1;
        _state1 ^= _state2;
        _state0 ^= _state3;
        _state2 ^= shifted;
        _state3 = BitOperations.RotateLeft(_state3, StateRotation);
        return result;
    }

    public static ulong SeedHash(int seed)
    {
        var hash = unchecked((ulong)seed * SplitMixIncrement + SplitMixIncrement);
        hash = unchecked((hash ^ (hash >> SplitMixFirstShift)) * SplitMixFirstMultiplier);
        hash = unchecked((hash ^ (hash >> SplitMixSecondShift)) * SplitMixSecondMultiplier);
        return hash ^ (hash >> SplitMixFinalShift);
    }

    public static ulong StreamHash(ulong seed, ulong stream)
    {
        var state = seed ^ unchecked(stream * SplitMixIncrement);
        return SplitMix64(ref state);
    }

    private static ulong SplitMix64(ref ulong state)
    {
        var mixed = state += SplitMixIncrement;
        mixed = (mixed ^ (mixed >> SplitMixFirstShift)) * SplitMixFirstMultiplier;
        mixed = (mixed ^ (mixed >> SplitMixSecondShift)) * SplitMixSecondMultiplier;
        return mixed ^ (mixed >> SplitMixFinalShift);
    }
}
