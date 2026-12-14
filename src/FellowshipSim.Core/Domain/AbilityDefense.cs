namespace FellowshipSim.Core.Domain;

public sealed record AbilityDefense(
    double IncomingDamageMultiplier,
    double PhysicalIncomingDamageMultiplier,
    double MagicalIncomingDamageMultiplier,
    bool Absorbs,
    IReadOnlyList<int> Effects)
{
    public double MultiplierOn(DamageSchool school) => IncomingDamageMultiplier * (school == DamageSchool.Magic ? MagicalIncomingDamageMultiplier : PhysicalIncomingDamageMultiplier);
}
