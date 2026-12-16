using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Core.Engine;

public sealed class ExternalHealing
{
    public const double LowestLandingShare = 0.30;

    public const double HighestLandingShare = 0.70;

    public const double MarginFloorShare = 0.01;

    private sealed record Defensive(Ability Ability, AbilityDefense? Defense, HashSet<int> LogIds);

    private readonly record struct LethalHit(TallyName Name, int Id);

    private readonly SimulationContext _ctx;

    private readonly List<Defensive> _defensives = [];

    private IncomingHitKind? _hitKind;

    private LethalHit? _lethal;

    private Ability? _missed;

    public ExternalHealing(SimulationContext ctx)
    {
        _ctx = ctx;
        Member = ctx.HeroMember;
        ctx.ExternalHealing = this;
        if (Member.Actor is Hero hero)
        {
            foreach (var ability in hero.Abilities)
            {
                if (GameDefensives.ByAbility.TryGetValue(ability.Id, out var defense))
                    _defensives.Add(new Defensive(ability, defense, [.. defense.Effects.Select(LogIds.Effect)]));
                else if (ability is IDefensiveEffect)
                    _defensives.Add(new Defensive(ability, null, []));
            }
        }
        Member.DamageTaken += (_, _, _, _) =>
        {
            _hitKind = null;
            _lethal = null;
            _missed = null;
        };
        Member.Died += (member, c) =>
        {
            if (_missed is { } missed) MissedDefensive?.Invoke(missed, c);
            c.Schedule(SimTime.Zero, after => after.Revive(member, 1.0), "Tank returns after a one-shot");
        };
    }

    public PartyMember Member { get; }

    public IEnumerable<Ability> Defensives => _defensives.Select(d => d.Ability);

    public event Action<PartyMember, double, SimulationContext>? Prevented;

    public event Action<TallyName, int, SimulationContext>? LethalBossMechanic;

    public event Action<Ability, SimulationContext>? MissedDefensive;

    public static bool IsBossMechanic(IncomingHitKind kind) =>
        kind is { Phase: IncomingHitPhase.Boss, Target: IncomingHitTarget.Tank, Periodic: false } && (kind.Flags & EffectCalculationFlags.Dodge) == 0;

    internal void Incoming(IncomingHitKind? kind)
    {
        _hitKind = kind;
        _lethal = null;
        _missed = null;
        if (kind == null || !IsBossMechanic(kind) || Member.Health.IsDead) return;
        var healing = Member.Health.Restore(Member.Health.Max - Member.Health.Current, _ctx);
        if (healing > 0) Prevent(healing, _ctx);
    }

    internal void Judge(in IncomingHit hit, double beforeAbsorbs, double absorbed, double amount, SimulationContext ctx)
    {
        if (_hitKind is not { } kind || !IsBossMechanic(kind) || amount < Member.Health.Current) return;
        _lethal = new LethalHit(hit.AbilityTallyName ?? TallyName.Of(hit.AbilityName), hit.AbilityId);
        if (ctx.Deaths) _missed = MissedBy(hit.School, beforeAbsorbs, absorbed, ctx);
    }

    private Ability? MissedBy(DamageSchool school, double beforeAbsorbs, double absorbed, SimulationContext ctx)
    {
        var now = ctx.CurrentTime;
        foreach (var defensive in _defensives)
        {
            if (!defensive.Ability.CanCast(ctx) || IsActive(defensive, now)) continue;
            var left = Math.Max(0.0, beforeAbsorbs * (defensive.Defense?.MultiplierOn(school) ?? 1.0) - absorbed);
            if (defensive.Ability is IDefensiveEffect effect) left = effect.DamageUnder(left, ctx);
            if (left < Member.Health.Current) return defensive.Ability;
        }
        return null;
    }

    private bool IsActive(Defensive defensive, SimTime now)
    {
        if (defensive.Ability is IDefensiveEffect effect) return effect.DefensiveUp(now);
        foreach (var aura in Member.Actor.Auras.Active(now))
        {
            if (defensive.LogIds.Contains(aura.LogId)) return true;
        }
        return false;
    }

    internal bool OneShot => _missed != null;

    internal double LandingHealth(SimulationContext ctx) =>
        ctx.Outcomes.RollDeathPrevention(LowestLandingShare, HighestLandingShare, ctx) * Member.Health.Max;

    internal void Prevent(double healing, SimulationContext ctx) => Prevented?.Invoke(Member, healing, ctx);

    internal void Rescue(double healing, SimulationContext ctx)
    {
        Prevent(healing, ctx);
        if (_lethal is { } lethal) LethalBossMechanic?.Invoke(lethal.Name, lethal.Id, ctx);
    }
}
