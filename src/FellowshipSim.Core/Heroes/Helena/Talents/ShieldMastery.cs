namespace FellowshipSim.Core.Heroes.Helena.Talents;

public partial class ShieldMastery : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

#pragma warning disable SIMFELL001
    public override void Bind(Hero hero) { }
#pragma warning restore SIMFELL001
}
