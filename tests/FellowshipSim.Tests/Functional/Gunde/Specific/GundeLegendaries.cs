using FellowshipSim.Core.Customization.Legendaries;
using FellowshipSim.Core.Heroes.Gunde.Abilities;

namespace FellowshipSim.Tests.Functional;

public class GundeLegendaries
{
    private static void AssertChancesOnAStream(double first, int rolls, IReadOnlyList<double> chances)
    {
        Assert.Equal(rolls, chances.Count);
        for (var i = 0; i < rolls; i++) Assert.Equal(1.0 - Math.Pow(1.0 - first, i + 1), chances[i], 1e-5);
    }

    [Theory]
    [InlineData(true, 5)]
    public void Bloody_Mess_Makes_Grim_Carve_Spin_2_More_Times(bool legendary, int spins)
    {
        var fight = StepFights.Gunde(legendaries: legendary ? [BloodyMess.HeadItemId] : null);

        fight.Cast<GrimCarve>();
        fight.Wait(3.0);

        Assert.Equal(spins, fight.Damage<GrimCarve>().Count);
    }

    [Fact]
    public void Bloody_Mess_Adds_Its_Two_Spins_On_Grim_Carves_Aoe_Period_Of_Half_A_Second()
    {
        var fight = StepFights.Gunde(legendaries: [BloodyMess.HeadItemId]);

        fight.Cast<GrimCarve>();
        fight.Wait(3.0);

        var spins = fight.Damage<GrimCarve>().Select(spin => spin.Time.TotalSeconds).ToList();
        double[] gaps = [0.467, 0.5, 0.5, 0.5];
        Assert.Equal(gaps.Length, spins.Count - 1);
        for (var i = 0; i < gaps.Length; i++) Assert.Equal(gaps[i], spins[i + 1] - spins[i], 0.002);
    }

    [Theory]
    [InlineData(true, 2)]
    public void Bleeding_Hearts_Gives_Heart_Splitter_2_Charges(bool legendary, int charges)
    {
        var fight = StepFights.Gunde(legendaries: legendary ? [BleedingHearts.ChestItemId] : null);
        Assert.Equal(charges, fight.Charges<HeartSplitter>());

        for (var cast = 0; cast < charges; cast++) fight.Cast<HeartSplitter>();

        using var check = new Checks(fight);
        check.Equal(0, fight.Charges<HeartSplitter>());
        check.False(fight.IsReady<HeartSplitter>());
    }

    [Fact]
    public void Bleeding_Hearts_Rolls_The_Double_Strike_Chance_Of_25_Percent_On_A_Controlled_Random_Bool()
    {
        var fight = StepFights.Gunde(legendaries: [BleedingHearts.ChestItemId]);
        var procs = fight.ForceProcs(key => key == BleedingHearts.ProcKey ? false : null);

        fight.Cast<HeartSplitter>();
        fight.Cast<HeartSplitter>();

        AssertChancesOnAStream(0.095754, 2, procs.ChancesOf(BleedingHearts.ProcKey));
    }

    [Fact]
    public void Bleeding_Hearts_Rolls_Again_In_The_Second_Strike_And_Never_Strikes_A_Third_Time()
    {
        var fight = StepFights.Gunde(legendaries: [BleedingHearts.ChestItemId]);
        var procs = fight.ForceProcs(key => key == BleedingHearts.ProcKey ? true : null);

        fight.Cast<HeartSplitter>();
        fight.Wait(2.0);

        using var check = new Checks(fight);
        check.Equal(2, procs.ChancesOf(BleedingHearts.ProcKey).Count);
        check.Equal(2, fight.Damage<HeartSplitter>().Count);
    }

    [Theory]
    [InlineData(0.0, 0.4)]
    [InlineData(1.0, 0.2)]
    public void Bleeding_Hearts_Second_Strike_Comes_After_Its_Delay_Between_Strikes_Of_0_4_Seconds_Over_Haste(double haste, double delay)
    {
        var fight = StepFights.Gunde(haste: haste, legendaries: [BleedingHearts.ChestItemId]);
        fight.ForceProcs(key => key == BleedingHearts.ProcKey ? true : null);

        fight.Cast<HeartSplitter>();
        fight.Wait(1.0);

        var strikes = fight.Damage<HeartSplitter>();
        Assert.Equal(2, strikes.Count);
        Assert.Equal(delay, (strikes[1].Time - strikes[0].Time).TotalSeconds, 0.002);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public void Bleeding_Hearts_Extra_Strike_Hits_Again_With_Its_Own_Exsanguinate(bool proc, int strikes)
    {
        var fight = StepFights.Gunde(legendaries: [BleedingHearts.ChestItemId]);
        fight.ForceProcs(key => key == BleedingHearts.ProcKey ? proc : null);

        fight.Cast<HeartSplitter>();

        using var check = new Checks(fight);
        check.Equal(strikes, fight.Damage<HeartSplitter>().Count);
        check.Equal(strikes, fight.Damage("Exsanguinate").Count);
        check.Equal(1, fight.CastsCompleted("Heart Splitter").Count);
        check.Equal(1, fight.Charges<HeartSplitter>());
    }

    [Theory]
    [InlineData(0.81, 1.0)]
    [InlineData(0.8, 0.0)]
    public void Bleeding_Hearts_Gives_Heart_Splitter_100_Percent_Crit_Above_80_Percent_Health(double health, double critChance)
    {
        var fight = StepFights.Gunde(legendaries: [BleedingHearts.ChestItemId]);
        fight.ForceProcs(key => key == BleedingHearts.ProcKey ? false : null);
        fight.SetHealth(health);

        fight.Cast<HeartSplitter>();

        Assert.Equal(critChance, fight.Damage<HeartSplitter>().Single().CritChance, 1e-9);
    }

    [Fact]
    public void Owed_In_Blood_Gives_Carrion_Onslaught_For_12_Seconds()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.Apply(OwedInBlood.Buff, stacks: 10);

        fight.Cast<OwedInBlood>();
        var end = fight.CompletedAt("Owed in Blood") + 12.0;

        fight.WaitUntil(end - 0.1);
        Assert.True(fight.Has(CarrionOnslaught.Buff));
        fight.WaitUntil(end + 0.1);
        Assert.False(fight.Has(CarrionOnslaught.Buff));
    }

    [Theory]
    [InlineData(84)]
    public void Carrion_Onslaught_Raises_The_Next_Blood_Arc_By_1_2_Plus_0_02_Per_Stack_Consumed(int stacks)
    {
        double BloodArcHit(int stacks)
        {
            var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]).WithoutDamageSpread();
            if (stacks > 0) fight.Apply(OwedInBlood.Buff, stacks: stacks);

            if (stacks > 0) fight.Cast<OwedInBlood>();
            fight.Cast<BloodArc>();

            return fight.Damage<BloodArc>().Single().Value;
        }

        AssertRatio(1.2 + 0.02 * stacks, BloodArcHit(stacks) / BloodArcHit(0));
    }

    [Fact]
    public void Carrion_Onslaught_Is_Used_Up_By_The_Next_Blood_Arc()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]).WithoutDamageSpread();
        fight.Apply(OwedInBlood.Buff, stacks: 10);

        fight.Cast<OwedInBlood>();
        fight.Cast<BloodArc>();
        var buffAfterFirstArc = fight.Has(CarrionOnslaught.Buff);
        fight.CastWhenReady("Blood Arc");

        var arcs = fight.Damage<BloodArc>();

        using var check = new Checks(fight);
        check.False(buffAfterFirstArc);
        check.Ratio(1.0 / (1.2 + 0.02 * 10), arcs[1].Value / arcs[0].Value);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    public void Carrion_Onslaught_Blood_Arc_Drops_A_Feather_Per_Third_Stack_Consumed(int stacks, int feathers)
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.ForceProcs(key => key == FellowshipSim.Core.Heroes.Gunde.Gunde.FeatherProcKey ? false : null);
        fight.Apply(OwedInBlood.Buff, stacks: stacks);

        fight.Cast<OwedInBlood>();
        fight.Cast<BloodArc>();
        fight.Wait(12.0);

        using var check = new Checks(fight);
        check.False(fight.Has(CarrionOnslaught.Feathers));
        check.Equal(feathers, fight.Stacks(OwedInBlood.Buff));
    }

    [Theory]
    [InlineData(true, 250)]
    public void Carrion_Onslaught_Raises_The_Maximum_Stacks_Of_Owed_In_Blood_From_150_To_250(bool legendary, int max)
    {
        var fight = StepFights.Gunde(legendaries: legendary ? [CarrionOnslaught.LegsItemId] : null);

        ((FellowshipSim.Core.Heroes.Gunde.Gunde)fight.Hero).CollectFeathers(fight.Context, 300);
        fight.Wait(1);
        Assert.Equal(max, fight.Stacks(OwedInBlood.Buff));
        fight.Cast<OwedInBlood>();

        Assert.Equal(max * fight.Hero.PrimaryAttribute(fight.Now), ((FellowshipSim.Core.Heroes.Gunde.Gunde)fight.Hero).Rend.RawTotal(fight.Enemy), 3);
    }

    [Fact]
    public void Carrion_Onslaught_Has_250_Stacks_Drop_83_Feathers_Over_16_Seconds()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.ForceProcs(key => key == FellowshipSim.Core.Heroes.Gunde.Gunde.FeatherProcKey ? false : null);
        ((FellowshipSim.Core.Heroes.Gunde.Gunde)fight.Hero).CollectFeathers(fight.Context, 300);
        fight.Wait(1);

        fight.Cast<OwedInBlood>();
        fight.Cast<BloodArc>();
        var arc = fight.CompletedAt("Blood Arc");

        using var check = new Checks(fight);
        fight.WaitUntil(arc + 16.0 - 0.1);
        check.Equal(3, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(arc + 16.0 + 0.1);
        check.False(fight.Has(CarrionOnslaught.Feathers));
        fight.Wait(1);
        check.Equal(83, fight.Stacks(OwedInBlood.Buff));
    }

    [Fact]
    public void Carrion_Onslaughts_Next_Blood_Arc_Replaces_The_Feathers_Left()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.ForceProcs(key => key == FellowshipSim.Core.Heroes.Gunde.Gunde.FeatherProcKey ? false : null);
        ((FellowshipSim.Core.Heroes.Gunde.Gunde)fight.Hero).CollectFeathers(fight.Context, 300);
        fight.Wait(1);
        fight.Cast<OwedInBlood>();
        fight.Cast<BloodArc>();
        var firstArc = fight.CompletedAt("Blood Arc");
        fight.WaitUntil(firstArc + 8.5);
        fight.Cast<OwedInBlood>();
        var consumed = 50;
        fight.CastWhenReady("Blood Arc");
        var secondArc = fight.CompletedAt("Blood Arc");

        using var check = new Checks(fight);
        check.Equal((int)Math.Round(consumed / 3.0) - 10, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(secondArc + 2.0 - 0.1);
        check.Equal((int)Math.Round(consumed / 3.0) - 10, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(secondArc + 2.0 + 0.1);
        check.False(fight.Has(CarrionOnslaught.Feathers));
    }

    [Fact]
    public void Carrion_Onslaught_Spends_A_Drop_While_20_Feathers_Are_Alive()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.ForceProcs(key => key == FellowshipSim.Core.Heroes.Gunde.Gunde.FeatherProcKey ? false : null);
        fight.Apply(OwedInBlood.Buff, stacks: 84);

        fight.Cast<OwedInBlood>();
        ((FellowshipSim.Core.Heroes.Gunde.Gunde)fight.Hero).CollectFeathers(fight.Context, 20);
        fight.Cast<BloodArc>();
        var waitingAfterFirstDrop = fight.Stacks(CarrionOnslaught.Feathers) == 18;
        fight.Wait(6.0);

        using var check = new Checks(fight);
        check.True(waitingAfterFirstDrop);
        check.Equal(20 + 18, fight.Stacks(OwedInBlood.Buff));
    }

    [Fact]
    public void Carrion_Onslaught_Is_Legendary_Power_793()
    {
        var legendary = new CarrionOnslaught();

        Assert.Equal(793, legendary.LegendaryPowerId);
        Assert.Equal([5900], legendary.ItemIds);
    }

    [Fact]
    public void Carrion_Onslaught_Drops_10_Feathers_At_Once_Then_10_Every_2_Seconds()
    {
        var fight = StepFights.Gunde(legendaries: [CarrionOnslaught.LegsItemId]);
        fight.ForceProcs(key => key == FellowshipSim.Core.Heroes.Gunde.Gunde.FeatherProcKey ? false : null);
        fight.Apply(OwedInBlood.Buff, stacks: 84);

        fight.Cast<OwedInBlood>();
        fight.Cast<BloodArc>();
        var arc = fight.CompletedAt("Blood Arc");

        using var check = new Checks(fight);
        check.Equal(18, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(arc + 2.0 - 0.1);
        check.Equal(18, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(arc + 2.0 + 0.1);
        check.Equal(8, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(arc + 4.0 - 0.1);
        check.Equal(8, fight.Stacks(CarrionOnslaught.Feathers));
        fight.WaitUntil(arc + 4.0 + 0.1);
        check.False(fight.Has(CarrionOnslaught.Feathers));
    }
}
