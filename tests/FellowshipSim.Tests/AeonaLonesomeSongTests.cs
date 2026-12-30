using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Aeona.Abilities;
using FellowshipSim.Core.Heroes.Aeona.Talents;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public class AeonaLonesomeSongTests
{
    private static double RecoveryGained(AeonaTalentFight fight, AeonaAbility spender)
    {
        fight.Hero.GainChrona(fight.Ctx, 100);
        fight.Stagger(fight.Ctx.HeroMember, 100);
        var before = fight.Hero.CooldownRecovery(fight.Now);
        spender.Execute(fight.Ctx, fight.Enemy);
        return fight.Hero.CooldownRecovery(fight.Now) - before;
    }

    [Fact]
    public void Oblivion_Applies_Effects_3266_And_2820_Together_For_0_5_Seconds()
    {
        var fight = new AeonaTalentFight(legendaries: [LonesomeSong.HeadItemId]);
        var before = fight.Hero.CooldownRecovery(fight.Now);
        Assert.Equal(1.0 + 2.0, RecoveryGained(fight, fight.Hero.Oblivion), 9);
        fight.RunTo(0.49);
        Assert.Equal(before + 3.0, fight.Hero.CooldownRecovery(fight.Now), 9);
        fight.RunTo(0.53);
        Assert.Equal(before, fight.Hero.CooldownRecovery(fight.Now), 9);
    }

    [Fact]
    public void Amend_Fate_And_Restore_Continuity_Apply_Effect_3266_Alone()
    {
        var amended = new AeonaTalentFight(legendaries: [LonesomeSong.HeadItemId]);
        Assert.Equal(1.0, RecoveryGained(amended, amended.Hero.AmendFate), 9);
        var restored = new AeonaTalentFight();
        Assert.Equal(1.0, RecoveryGained(restored, restored.Hero.RestoreContinuity), 9);
    }
}
