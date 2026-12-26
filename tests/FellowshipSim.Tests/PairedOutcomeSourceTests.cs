using FellowshipSim.Core.APL;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine;
using FellowshipSim.Engine.Ranking;

namespace FellowshipSim.Tests;

public class PairedOutcomeSourceTests
{
    private static readonly ProcKey First = ProcKey.Of("Paired test first");

    private static readonly ProcKey Second = ProcKey.Of("Paired test second");

    private static readonly Hero Rime = HeroImporter.Import(RankingFixture.Profile("Rime").Build);

    private static MonteCarloSimulator Simulator(string hero, out FightOptions fight)
    {
        var profile = RankingFixture.Profile(hero);
        fight = new SimSettings(1, 60).FightFor(profile);
        return new MonteCarloSimulator(profile.Build, AplParser.ParseScript(profile.ActionList));
    }

    [Fact]
    public void A_Proc_Has_Its_Chance_At_Each_Roll_Whatever_The_Rolls_Before()
    {
        const int fights = 40_000;
        double[] chances = [0.1, 0.4, 0.02, 1, 0.3, 0, 0.6];
        var procs = new int[chances.Length];
        var both = 0;
        var source = new PairedOutcomeSource();
        for (var seed = 1; seed <= fights; seed++)
        {
            var ctx = new SimulationContext(Rime);
            source.Begin(ctx, seed);
            var rolled = chances.Select(c => source.RollProc(First, c, ctx)).ToArray();
            for (var i = 0; i < chances.Length; i++) procs[i] += rolled[i] ? 1 : 0;
            both += rolled[1] && rolled[4] ? 1 : 0;
        }
        for (var i = 0; i < chances.Length; i++) Assert.Equal(chances[i], (double)procs[i] / fights, 4 * Math.Sqrt(0.25 / fights));
        Assert.Equal(0.4 * 0.3, (double)both / fights, 4 * Math.Sqrt(0.12 / fights));
    }

    [Fact]
    public void Rolls_Of_One_Proc_Leave_The_Rolls_Of_Another_As_They_Were()
    {
        IReadOnlyList<bool> SecondsWith(int others)
        {
            var source = new PairedOutcomeSource();
            var ctx = new SimulationContext(Rime);
            source.Begin(ctx, 11);
            return [.. Enumerable.Range(0, 50).Select(_ =>
            {
                for (var i = 0; i < others; i++) source.RollProc(First, 0.5, ctx);
                return source.RollProc(Second, 0.3, ctx);
            })];
        }
        Assert.Equal(SecondsWith(0), SecondsWith(3));
        Assert.Contains(true, SecondsWith(0));
    }

    [Theory]
    [InlineData("Rime", RankMeasure.Dps)]
    [InlineData("Helena", RankMeasure.Ehrps)]
    [InlineData("Xavian", RankMeasure.Ehrps)]
    [InlineData("Sylvie", RankMeasure.Hps)]
    [InlineData("Aeona", RankMeasure.Hps)]
    public void The_Measures_Alone_Are_Equal_To_The_Last_Bit_To_Those_Of_A_Sim_With_Its_Whole_Report(string hero, RankMeasure measure)
    {
        var simulator = Simulator(hero, out var fight);
        var duration = SimTime.FromSeconds(60);
        var measures = simulator.RunMeasures(0, 100, duration, fight: fight);
        var whole = simulator.RunChunk(0, duration, int.MaxValue, fight: fight with { PairedRolls = true }, targetError: 1);
        Assert.Equal(100, whole.Count);
        Assert.Equal(whole.FightDps, measures.Dps);
        Assert.Equal(whole.LengthSum, measures.Seconds);
        Assert.Equal(measure == RankMeasure.Ehrps, measures.Ehrps != null);
        Assert.Equal(measure == RankMeasure.Hps, measures.Hps != null);
        if (measure == RankMeasure.Hps) Assert.Equal(whole.Report.Health!.Series!.FightHps, measures.Hps);
        if (measure != RankMeasure.Ehrps) return;
        Assert.Equal(whole.ErrorMoments.Fights, measures.Ehrps!.Aggregate(new DpsMoments(), (moments, value) => moments.Merge(new DpsMoments(1, value, 0))));
        Assert.Equal(whole.ErrorMoments.UnmitigatedDamage, measures.UnmitigatedDamage, whole.ErrorMoments.UnmitigatedDamage * 1e-12);
    }

    [Theory]
    [InlineData("Rime")]
    [InlineData("Helena")]
    [InlineData("Sylvie")]
    public void A_Fight_Has_The_Same_Measures_On_Any_Worker_And_After_Any_Fight(string hero)
    {
        var simulator = Simulator(hero, out var fight);
        var duration = SimTime.FromSeconds(60);
        var together = simulator.RunMeasures(0, 6, duration, fight: fight);
        var apart = Simulator(hero, out _).RunMeasures(4, 2, duration, fight: fight);
        Assert.Equal(together.Dps[4..], apart.Dps);
        Assert.Equal(together.Ehrps?[4..], apart.Ehrps);
        Assert.Equal(together.Hps?[4..], apart.Hps);
    }
}
