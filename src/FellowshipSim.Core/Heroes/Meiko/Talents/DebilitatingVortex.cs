namespace FellowshipSim.Core.Heroes.Meiko.Talents;

public partial class DebilitatingVortex : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

#pragma warning disable SIMFELL001
    public override void Bind(Hero hero) { }
#pragma warning restore SIMFELL001
}
