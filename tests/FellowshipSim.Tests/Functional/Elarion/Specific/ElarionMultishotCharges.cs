using FellowshipSim.Core.APL;
using FellowshipSim.Core.APL.Editing;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Elarion.Abilities;
using FellowshipSim.Core.Heroes.Elarion.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.UI.Apl;

namespace FellowshipSim.Tests.Functional;

public class ElarionMultishotCharges
{
    private const string MultishotFirst = """
        actions=shoot
        actions+=/multishot
        actions+=/highwind_arrow
        actions+=/focused_shot
        """;

    private readonly record struct ListFight(int PlainMultishots, int EmpoweredMultishots, int ThirdArrivals);

    private static ListFight Run(int enemies, params int[] talents)
    {
        var build = new CharacterBuild { Name = "Test Elarion", Hero = "Elarion", PrimaryStat = 1000, Talents = talents.ToList() };
        var hero = HeroImporter.Import(build);
        var plain = 0;
        var empowered = 0;
        var arrivals = 0;
        var arrivalsInCast = 0;
        hero.GetAbility<Multishot>()!.Cast += (_, wasEmpowered) =>
        {
            if (wasEmpowered) empowered++;
            else plain++;
            Assert.True(plain <= arrivals, $"{plain} Multishots without an empowering buff after {arrivals} Highwind Arrows with a third arrival");
        };
        hero.GetAbility<HighwindArrow>()!.Hit += (in hit) =>
        {
            if (++arrivalsInCast == 3) arrivals++;
        };
        hero.GetAbility<HighwindArrow>()!.Cast += _ => arrivalsInCast = 0;
        new MonteCarloSimulator(() => hero, AplParser.ParseScript(MultishotFirst))
            .Run(SimTime.FromSeconds(300), 1, enemies, degreeOfParallelism: 1, seeds: FightSeeds.Of(1));
        return new ListFight(plain, empowered, arrivals);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_List_With_Multishot_First_Never_Casts_It_On_Fewer_Than_3_Enemies(int enemies)
    {
        var fight = Run(enemies);

        Assert.Equal(new ListFight(0, 0, 0), fight);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(8)]
    public void A_List_With_Multishot_First_Casts_It_Once_Per_Highwind_Arrow_On_3_Or_More_Enemies(int enemies)
    {
        var fight = Run(enemies);

        Assert.InRange(fight.PlainMultishots, 1, fight.ThirdArrivals);
        Assert.InRange(fight.PlainMultishots, fight.ThirdArrivals - 1, fight.ThirdArrivals);
    }

    [Fact]
    public void A_List_With_Multishot_First_Casts_It_On_1_Enemy_With_Focused_Expanse_Alone()
    {
        var fight = Run(1, FocusedExpanse.TalentId);

        Assert.Equal(0, fight.PlainMultishots);
        Assert.True(fight.EmpoweredMultishots > 0);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(8, 1)]
    public void A_Highwind_Arrow_Gives_1_Charge_At_Its_3rd_Arrival_By_Its_Bounce_HitsForProc(int enemies, int charges)
    {
        var fight = StepFights.Elarion(enemies: enemies);

        fight.Cast<HighwindArrow>();
        fight.Wait(3.0);

        Assert.Equal(charges, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void A_Final_Crescendo_Highwind_Arrow_With_9_Targets_Gives_1_Charge()
    {
        var fight = StepFights.Elarion(enemies: 9, talents: [FinalCrescendo.TalentId]);
        fight.Apply(FinalCrescendo.Buff, stacks: 3);

        fight.Cast<HighwindArrow>();
        fight.Wait(3.0);

        Assert.True(fight.Damage<HighwindArrow>().Count > 3);
        Assert.Equal(1, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void Charges_Stop_At_5_By_The_StackCountMax_Of_Effect_1898()
    {
        var fight = StepFights.Elarion(enemies: 3).WithMultishotCharges();

        fight.Cast<HighwindArrow>();
        fight.Wait(3.0);

        Assert.Equal(5, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void A_Multishot_Without_An_Empowering_Buff_Spends_1_Charge()
    {
        var fight = StepFights.Elarion().WithMultishotCharges();

        fight.Cast<Multishot>();

        Assert.Equal(4, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void A_Multishot_With_Skystriders_Supremacy_Spends_No_Charge()
    {
        var fight = StepFights.Elarion().WithMultishotCharges();
        fight.Cast<SkystridersSupremacy>();

        fight.Cast<Multishot>();

        Assert.Equal(5, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void A_Multishot_With_Focused_Expanse_Spends_No_Charge()
    {
        var fight = StepFights.Elarion(talents: [FocusedExpanse.TalentId]).WithMultishotCharges();
        fight.Apply(FocusedExpanse.Buff);

        fight.Cast<Multishot>();

        Assert.False(fight.Has(FocusedExpanse.Buff));
        Assert.Equal(5, fight.Stacks(Multishot.Charge));
    }

    [Fact]
    public void A_Multishot_Without_A_Charge_Is_Refused_With_The_Three_Requirements()
    {
        var attempt = StepFights.Elarion().TryCast(Multishot.AbilityName);

        Assert.Equal(CastRefusalKind.Requirement, attempt.Refusal.Kind);
        Assert.Equal("Multishot needs a Multishot Charge, Skystrider's Supremacy or Focused Expanse", attempt.Reason);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void A_List_Reads_The_Charges_As_Those_Of_Any_Ability(int stacks, bool acts)
    {
        var fight = StepFights.Elarion();
        fight.Cast<SkystridersSupremacy>();
        if (stacks > 0) fight.Apply(Multishot.Charge, stacks: stacks);

        var list = AplParser.ParseScript("actions=multishot,if=charges=2&cooldown.multishot.charges=2&cooldown.multishot.up").Bind(fight.Hero);

        Assert.Equal(acts, list.TryAct(fight.Context));
    }

    [Theory]
    [InlineData(0, 0, 0, double.MaxValue, double.MaxValue)]
    [InlineData(2, 2, 1, 0, double.MaxValue)]
    [InlineData(5, 5, 1, 0, 0)]
    public void Each_Cooldown_Value_Of_Multishot_Follows_Its_Charges(int stacks, double charges, double ready, double remains, double fullRecharge)
    {
        var fight = StepFights.Elarion();
        if (stacks > 0) fight.Apply(Multishot.Charge, stacks: stacks);

        Assert.Equal(charges, Read("charges"));
        Assert.Equal(charges, Read("charges_fractional"));
        Assert.Equal(ready, Read("ready"));
        Assert.Equal(remains, Read("remains"));
        Assert.Equal(fullRecharge, Read("full_recharge_time"));
        Assert.Equal(0, Read("duration"));

        double Read(string property) =>
            AplParser.ParseExpression($"cooldown.multishot.{property}").EvaluateNumeric(fight.Hero, fight.Context);
    }

    [Fact]
    public void The_3rd_Arrow_Of_An_Empowered_Multishot_On_2_Enemies_Goes_To_The_Main_Target()
    {
        var fight = StepFights.Elarion(enemies: 2);
        var main = fight.Enemies()[1];
        var arrows = new List<EnemyTarget>();
        fight.Ability<Multishot>().Hit += (in hit) => arrows.Add(hit.Target!);
        fight.Cast<SkystridersSupremacy>();

        fight.Cast<Multishot>(target: main);

        Assert.Equal([fight.Enemies()[0], main, main], arrows);
    }

    [Fact]
    public void The_Editors_Name_The_Charges_By_The_Cooldown_Alone()
    {
        var vocabulary = AplVocabulary.For("Elarion");

        Assert.Contains("charges", Completions.For(vocabulary, "cooldown.multishot.").Select(item => item.Text));
        Assert.DoesNotContain("multishot_charge", Completions.For(vocabulary, "buff.multi").Select(item => item.Text));
    }

    [Fact]
    public void The_Last_Fervent_Supremacy_And_Focused_Expanse_Stacks_Spend_No_Charge_By_Multishots_End_Graph()
    {
        var fight = StepFights.Elarion(talents: [FerventSupremacy.TalentId, FocusedExpanse.TalentId]);
        fight.Apply(Multishot.Charge, stacks: 2);
        fight.Cast<SkystridersSupremacy>();
        fight.Apply(FocusedExpanse.Buff);
        var charges = new List<int>();

        for (var i = 0; i < 6; i++)
        {
            fight.Set(Core.Heroes.Elarion.Elarion.Focus, 100);
            fight.Cast<Multishot>();
            charges.Add(fight.Stacks(Multishot.Charge));
        }

        Assert.Equal([2, 2, 2, 2, 2, 1], charges);
    }

    [Fact]
    public void Skystriders_Supremacy_Allows_Every_Multishot_For_4_Seconds_Without_A_Charge()
    {
        var fight = StepFights.Elarion();
        var empowered = new List<bool>();
        fight.Ability<Multishot>().Cast += (_, wasEmpowered) => empowered.Add(wasEmpowered);
        fight.Cast<SkystridersSupremacy>();

        fight.Cast<Multishot>();
        fight.Cast<Multishot>();
        fight.WaitUntil(3.9);
        Assert.Equal(1, fight.Stacks(SkystridersSupremacy.Buff));
        fight.WaitUntil(4.5);

        Assert.Equal([true, true], empowered);
        Assert.Equal(CastRefusalKind.Requirement, fight.TryCast(Multishot.AbilityName).Refusal.Kind);
    }

    [Theory]
    [InlineData(20, false, 20)]
    [InlineData(24, false, 20)]
    [InlineData(24, true, 20)]
    public void A_Multishot_Hits_At_Most_20_Enemies_By_Its_Selections_MaxNumberOfTargets(int enemies, bool empowered, int hits)
    {
        var fight = StepFights.Elarion(enemies: enemies).WithoutDamageSpread().WithMultishotCharges();
        if (empowered) fight.Cast<SkystridersSupremacy>();
        var struck = new List<EnemyTarget>();
        fight.Ability<Multishot>().Hit += (in hit) => struck.Add(hit.Target!);

        fight.Cast<Multishot>();

        Assert.Equal(hits, struck.Count);
        Assert.Equal(hits, struck.Distinct().Count());
    }

    [Fact]
    public void A_Multishot_On_24_Enemies_Has_The_Falloff_Of_20()
    {
        Assert.Equal(PlainHit(20), PlainHit(24), 6);

        static double PlainHit(int enemies)
        {
            var fight = StepFights.Elarion(enemies: enemies).WithoutDamageSpread().WithMultishotCharges();
            fight.Cast<Multishot>(crit: false);
            return fight.Damage<Multishot>()[0].Value;
        }
    }
}
