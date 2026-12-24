using FellowshipSim.Core.Heroes.Rime.Abilities;
using FellowshipSim.Core.Heroes.Rime.Talents;

namespace FellowshipSim.Tests.Functional;

public class RimeHasteBreakpoints
{
    [Theory]
    [InlineData(0.00)]
    [InlineData(0.05)]
    [InlineData(0.20)]
    [InlineData(0.50)]
    public void Bursting_Ice_Hits_Once_Per_Full_Tick_Plus_A_Partial_Over_0_1_Seconds(double haste)
    {
        var tick = 0.5 / (1 + haste);
        var hits = FullTicks(3.0, tick) + PartialTick(3.0, tick, 0.1);
        var fight = StepFights.Rime(haste: haste);

        fight.Cast<BurstingIce>();
        fight.Wait(4.0);

        Assert.Equal(hits, fight.Damage<BurstingIce>().Count);
    }

    [Theory]
    [InlineData(false, false, 0.00)]
    [InlineData(false, false, 0.25)]
    [InlineData(true, false, 0.15)]
    [InlineData(true, false, 0.50)]
    [InlineData(false, true, 0.00)]
    public void Freezing_Torrent_Hits_On_Cast_Once_Per_Full_Tick_Plus_A_Partial_For_Any_Time_Left(bool supreme, bool soulfrost,
        double haste)
    {
        var channel = supreme ? 2.8 : 2.0;
        var tick = 0.4 / (soulfrost ? 1.4 : 1.0) / (1 + haste);
        var hits = 1 + FullTicks(channel, tick) + PartialTick(channel, tick, 1e-6);
        var talents = new List<int>();
        if (supreme) talents.Add(SupremeTorrent.TalentId);
        if (soulfrost) talents.Add(SoulfrostTorrent.TalentId);
        var fight = StepFights.Rime(haste: haste, talents: [.. talents]);
        if (soulfrost) fight.Apply(SoulfrostTorrent.Buff);

        fight.Cast<FreezingTorrent>();
        fight.Wait(1.0);

        Assert.Equal(hits, fight.Damage<FreezingTorrent>().Count);
    }
}
