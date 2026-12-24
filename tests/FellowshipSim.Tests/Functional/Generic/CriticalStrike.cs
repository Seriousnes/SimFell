using FellowshipSim.Core.Heroes.Rime.Abilities;
using FellowshipSim.Core.Heroes.Rime.Talents;

namespace FellowshipSim.Tests.Functional;

public class CriticalStrike
{
    private const string NoCritPower = "no crit power";
    private const string BitingColdTalent = "Biting Cold";

    private static StepDriver Rime(string source, double critChance = 0) => source switch
    {
        NoCritPower => StepFights.Rime(crit: critChance),
        BitingColdTalent => StepFights.Rime(crit: critChance, talents: [BitingCold.TalentId]),
        _ => throw new ArgumentException(source),
    };

    [Theory]
    [InlineData(0.5, NoCritPower, 0.0)]
    public void Crit_Power_Scales_Critical_Strikes(double critChance, string source, double critPower)
    {
        var plainScenario = Rime(source).WithoutDamageSpread();

        plainScenario.Cast<FrostBolt>(crit: false);
        var plainDamage = plainScenario.Damage<FrostBolt>().First().Value;

        var critScenario = Rime(source, critChance).WithoutDamageSpread();
        Assert.True(critScenario.CritChance() < 1.0);

        critScenario.Cast<FrostBolt>(crit: true);
        var critDamage = critScenario.Damage<FrostBolt>().First().Value;

        AssertRatio(2 * (1 + critPower), critDamage / plainDamage);
    }

    [Theory]
    [InlineData(1.5, BitingColdTalent, 0.1)]
    public void Crit_Power_And_Crit_Chance_Over_100_Percent_Scale_Grievous_Crits(double critChance, string source, double critPower)
    {
        var plainScenario = Rime(source).WithoutDamageSpread();

        plainScenario.Cast<FrostBolt>(crit: false);
        var plainDamage = plainScenario.Damage<FrostBolt>().First().Value;

        var critScenario = Rime(source, critChance).WithoutDamageSpread();
        var heroCritChance = critScenario.CritChance();

        critScenario.Cast<FrostBolt>(crit: true);
        var critDamage = critScenario.Damage<FrostBolt>().First().Value;

        AssertRatio(2 * (1 + critPower) + (heroCritChance - 1), critDamage / plainDamage);
    }
}
