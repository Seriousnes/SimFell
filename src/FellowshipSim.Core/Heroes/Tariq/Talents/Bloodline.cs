namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public partial class Bloodline : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero is not Tariq tariq) return;
        tariq.FuryPerSecond += Tuned.PassiveResourceGenerationFuryPerTick * tariq.Tuned.HeroMaxResources;
        tariq.LosesFuryOutOfCombat = false;
    }
}
