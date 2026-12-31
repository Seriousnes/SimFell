using FellowshipSim.Core.Heroes.Helena.Talents;
using HelenaHero = FellowshipSim.Core.Heroes.Helena.Helena;

namespace FellowshipSim.Engine.Replay.Heroes.Helena;

internal sealed class ToughnessHitPart(SimulationContext ctx) : IHeroHitPart
{
    private const double LoggedTierTolerance = 0.005;

    private const EffectCalculationFlags MartialCommandFlags =
        EffectCalculationFlags.PhysicalIncomingDamageMultiplier | EffectCalculationFlags.MagicalIncomingDamageMultiplier;

    private int _allyTier = HelenaHero.ToughnessTierReductions.Length;
    private bool _underMartialCommand;

    public double DamageTakenFactor =>
        _underMartialCommand ? MartialCommand.AllyMultiplierAt(_allyTier) / MartialCommand.AllyMultiplierAtTopLevel : 1.0;

    public double? ResourceShare(LogHitTaken hit, ResourceDef resource) =>
        resource == HelenaHero.Toughness ? hit.HeroValue(ToughnessScriptFields.TierShare) : null;

    public void BeforeHit(LogHitTaken hit, in IncomingHit incoming, double loggedRemaining)
    {
        _underMartialCommand = (incoming.Flags & MartialCommandFlags) != 0
            && ctx.Player.Auras.Active(ctx.CurrentTime).Any(a => a.LogId == MartialCommand.PartyBuff.LogId);
        if (!_underMartialCommand) return;
        if (hit.HeroValue(ToughnessScriptFields.AllyShare) is { } share) _allyTier = HelenaHero.ToughnessTier(share);
        if (!hit.SumHolds || hit.Overkill > 0 || hit.Immune || loggedRemaining <= 0) return;
        var outcome = IncomingOutcomes.FromHitType(hit.HitType);
        var read = _allyTier;
        if (GivesLogged(incoming, outcome, loggedRemaining)) return;
        for (var tier = HelenaHero.ToughnessTierReductions.Length; tier >= 0; tier--)
        {
            _allyTier = tier;
            if (GivesLogged(incoming, outcome, loggedRemaining)) return;
        }
        _allyTier = read;
    }

    private bool GivesLogged(in IncomingHit incoming, IncomingHitOutcome outcome, double loggedRemaining) =>
        Math.Abs(ctx.Mitigate(ctx.HeroMember, incoming, outcome).Remaining - loggedRemaining) <= LoggedTierTolerance * loggedRemaining;
}
