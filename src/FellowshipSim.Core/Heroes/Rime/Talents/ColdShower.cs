using FellowshipSim.Core.Heroes.Rime.Abilities;

namespace FellowshipSim.Core.Heroes.Rime.Talents;

public partial class ColdShower : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("cold_shower");
    public static readonly ProcKey IcyFlowProcKey = ProcKey.Of("cold_shower_icy_flow");

    public const double ImpactDelaySeconds = 10.0 / 30.0;

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var comet = hero.GetAbility<IceComet>();
        if (comet == null) return;
        hero.OnChannelTick += (ability, target, _, ctx) =>
        {
            if (ability is not FreezingTorrent || target == null) return;
            var procKey = hero.Auras.HasAura(IcyFlow.Buff, ctx.CurrentTime) ? IcyFlowProcKey : ProcKey;
            if (ctx.Outcomes.RollProc(procKey, Tuned.ChanneledBeamSingleDamageTalentOnTargetPulsatingAoeFreeCastProcChance, ctx))
            {
                comet.FreeCast(ctx, target, source: this, countsAsCast: true, impactDelaySeconds: Tuned.ImpactDelaySeconds);
            }
        };
    }
}
