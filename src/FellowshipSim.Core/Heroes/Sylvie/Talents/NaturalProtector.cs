namespace FellowshipSim.Core.Heroes.Sylvie.Talents;

/// <summary>
/// Talent 173: "Your Ironleaf Ward and Safe Haven abilities shield players for 15 seconds, absorbing up to 1755% intellect
/// damage. Damage dealt to the shield is reduced by 50%." Effect 2240 (<c>TargetAbsorb.Duration</c> 18 s,
/// <c>AbsorbConsumptionScaler</c> 0.5): 17.55 × Intellect × (1 + Expertise) (WP05's absorb amount), on the warded ally and on
/// each member a Safe Haven covers, once a haven (<see cref="Entered"/>).
/// </summary>
public partial class NaturalProtector : Talent
{
    public const int AbsorbEffectId = 2240;

    public override string Name => TalentName;
    public override int Id => TalentId;

    // The haven's end and the members shielded in it; a haven buff's gain after the end starts the next haven.
    private SimTime _havenEnds;
    private readonly HashSet<PartyMember> _shielded = new();
    private SimulationContext? _fight;

    public override void Bind(Hero hero)
    {
        var sylvie = (Sylvie)hero;
        void Shield(SimulationContext ctx, PartyMember member, Ability ability)
        {
            var now = ctx.CurrentTime;
            double amount = Constants.TargetAbsorbIntellectCoefficient * hero.PrimaryAttribute(now) * (1.0 + hero.Expertise(now));
            ctx.ApplyAbsorb(member, hero, AbsorbEffectId, amount, Constants.TargetAbsorbDuration, Constants.TargetAbsorbAbsorbDamageMitigation, ability);
        }
        sylvie.IronleafWard.Warded += (ctx, member) => Shield(ctx, member, sylvie.IronleafWard);

        void Gained(Aura aura, int before, PartyMember member)
        {
            if (before != 0 || aura.LogId != Abilities.SafeHaven.Buff.LogId || _fight is not { } ctx) return;
            if (Entered(ctx.CurrentTime, member)) Shield(ctx, member, sylvie.SafeHaven);
        }
        hero.FightBegun += ctx =>
        {
            _fight = ctx;
            _havenEnds = SimTime.Zero;
            _shielded.Clear();
            foreach (var member in ctx.Party)
                if (!member.IsHero) member.Actor.Auras.OnGained += (aura, before, _) => Gained(aura, before, member);
        };
        // The hero outlives each fight, so its own aura gains are bound once.
        hero.Auras.OnGained += (aura, before, _) =>
        {
            if (_fight?.HeroMember is { } member) Gained(aura, before, member);
        };
    }

    /// <summary>
    /// A member gained the haven's buff (<see cref="Abilities.SafeHaven.Buff"/>) at <paramref name="now"/>: true when it is its first in
    /// the haven, which shields it. A gain after the haven's <see cref="Abilities.SafeHaven.AbilityDuration"/> starts the next haven.
    /// Combat logs, the 26 Sylvie slices of patch 0.5.1.0, 310 Safe Haven casts: each member a haven covers has one 1002240 of
    /// it (1,188 member-havens; 263 of them with the member leaving and coming back, 2 to 9 gains of 1002269), 1,023 at the
    /// cast and 190 later, each in the millisecond of that member's first gain of 1002269 in the haven (3nm4cBv9ACQw7THd fight
    /// 7: cast 28.349, member 76 at 31.623; cast 97.335, member 76 at 97.471).
    /// </summary>
    private bool Entered(SimTime now, PartyMember member)
    {
        if (now >= _havenEnds)
        {
            _havenEnds = now + SimTime.FromSeconds(Abilities.SafeHaven.AbilityDuration);
            _shielded.Clear();
        }
        return _shielded.Add(member);
    }
}
