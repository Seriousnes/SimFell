namespace FellowshipSim.Core.Heroes.Aeona.Talents;

public partial class ParadoxicalTwist : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var aeona = (Aeona)hero;
        var barrage = aeona.TemporalBarrage;
        barrage.Empowered = aeona.FleetingHour.IsActive;
        barrage.EmpoweredMultiplier = Tuned.EmpoweredDamageMultiplier;
        barrage.CleaveTargets = Tuned.EmpoweredCleaveMaxAdditionalTargets;
        barrage.CleaveMultiplier = Tuned.EmpoweredCleaveDamageMultiplier;
        barrage.CleaveChrona = Tuned.EmpoweredCleaveResourceGainPerAdditionalTarget;
        barrage.EmpoweredHeal += member =>
            aeona.DeferredFate.Cleanse(member, Tuned.EmpoweredStaggerRemovalInPercentage * member.Health.Max);
    }
}
