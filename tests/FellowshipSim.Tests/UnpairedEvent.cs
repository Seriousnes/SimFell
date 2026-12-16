using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

internal readonly record struct UnpairedEvent(string Fight, double Time, UnitRef Attacker, int? HitAbilityId, int AbsorbId, double Amount)
{
    public static UnpairedEvent Of(string fight, LogAbsorbed absorbed) =>
        new(fight, absorbed.Time, absorbed.Attacker, absorbed.HitAbilityId, absorbed.AbilityId, absorbed.Amount);

    public override string ToString() => $"{Fight} @ {Time:F3} attacker {Attacker.Id}/{Attacker.Instance}, hit ability {HitAbilityId}, absorb {AbsorbId}: {Amount}";
}
