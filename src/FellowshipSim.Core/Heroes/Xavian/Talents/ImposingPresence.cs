namespace FellowshipSim.Core.Heroes.Xavian.Talents;

public partial class ImposingPresence : Talent
{
    public override string Name => TalentName;
    public override int Id => TalentId;

#pragma warning disable SIMFELL001
    public override void Bind(Hero hero) { }
#pragma warning restore SIMFELL001
}
