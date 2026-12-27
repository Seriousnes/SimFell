using FellowshipSim.Core.APL;
using FellowshipSim.Core.APL.Debugging;
using FellowshipSim.Core.APL.Editing;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Vigour;
using FellowshipSim.Core.Heroes.Vigour.Talents;
using FellowshipSim.Core.Import;
using FellowshipSim.Engine.Simc;
using FellowshipSim.LanguageServer;

namespace FellowshipSim.Tests.Apl;

public class AplHoldTests
{
    private const string RadiantRunes = "Radiant Runes";

    private static readonly AplVocabulary Vocabulary = AplVocabulary.For("Vigour");

    private static readonly SimcLanguage Language = new();

    private readonly record struct HoldFight(SimulationContext Ctx, Vigour Hero);

    private static CharacterBuild Build(params int[] talents) =>
        new() { Hero = "Vigour", PrimaryStat = 200, Stamina = 500, Talents = talents.ToList() };

    private static HoldFight Fight(params int[] talents)
    {
        var hero = (Vigour)HeroImporter.Import(Build(talents));
        var ctx = new SimulationContext(hero);
        ctx.MakeParty([
            new PartyMemberSpec("Tanky", Role.Tank, "Helena", 600, 700),
            new PartyMemberSpec("Frosty", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Sparky", Role.Dps, "Ardeos", 500, 300)]);
        for (var i = 1; i <= 5; i++) ctx.AddEnemy(1, i, "Enemy", maxHealth: 100_000_000);
        hero.CurrentTarget = ctx.ActiveEnemies[0];
        hero.ResetForIteration();
        hero.BeginFight(ctx);
        return new HoldFight(ctx, hero);
    }

    private static void RunTo(SimulationContext ctx, double seconds)
    {
        ctx.Schedule(SimTime.FromSeconds(seconds) - ctx.CurrentTime, _ => { }, "Test");
        ctx.RunUntil(SimTime.FromSeconds(seconds));
    }

    private static bool Act(HoldFight fight, string list, bool bound = true)
    {
        var lists = AplParser.ParseScript(list);
        if (bound) return lists.Bind(fight.Hero).TryAct(fight.Ctx);
        var action = lists.Actions[0];
        return action.CanExecute(fight.Hero, fight.Ctx) && action.Execute(fight.Hero, fight.Ctx);
    }

    private static int Branded(HoldFight fight) => fight.Ctx.ActiveEnemies.Count(fight.Hero.Soulbrand.Brands);

    private static int Shielded(HoldFight fight) => fight.Ctx.Party.Count(member => member.AbsorbAmount(fight.Ctx.CurrentTime) > 0);

    [Theory]
    [InlineData("soulbrand,hold=1", true)]
    [InlineData("soulbrand,hold=0", false)]
    [InlineData("soulbrand", false)]
    public void Hold_Is_Read_From_The_Action_Line(string line, bool hold) =>
        Assert.Equal(hold, AplParser.ParseActionLine($"actions={line}")!.Hold);

    [Fact]
    public void Hold_Is_Written_After_Use_While_Casting()
    {
        const string line = "soulbrand,use_while_casting=1,hold=1,interrupt_immediate=1";
        Assert.Equal(line, AplParser.ParseActionLine($"actions={line}")!.ToString());
    }

    [Fact]
    public void Document_Holds_Hold_As_A_Switch()
    {
        const string text = "actions+=/soulbrand,use_while_casting=1,hold=1,interrupt_if=buff.runic_proliferation.up,if=buff.runic_proliferation.up\nactions+=/luminous_barrier\n";
        var actions = AplDocument.Parse(text);

        Assert.True(actions[0].Hold);
        Assert.Null(actions[0].Arguments);
        Assert.Equal(new AplDocumentAction("luminous_barrier"), actions[1]);
        var (written, errors) = AplDocument.Write(actions);
        Assert.Empty(errors);
        Assert.Equal(text, written);
        Assert.Equal(new AplDocumentAction("luminous_barrier", Hold: true), Assert.Single(AplDocument.Parse("actions+=/luminous_barrier,hold=1")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Soulbrands_Record_Has_A_Tap_Of_1_Rune_On_1_Enemy_And_A_Held_Cast_Of_1_2_Seconds_And_2_Runes_On_4(bool bound)
    {
        var tap = Fight();
        Assert.True(Act(tap, "actions=soulbrand", bound));
        Assert.Null(tap.Hero.CurrentCast);
        Assert.Equal(2, tap.Hero.RunesHeld, 9);
        Assert.Equal(1, Branded(tap));

        var held = Fight();
        Assert.True(Act(held, "actions=soulbrand,hold=1", bound));
        Assert.Equal(1.2, held.Hero.CurrentCast!.EndTime.TotalSeconds, 3);
        Assert.Equal(3, held.Hero.RunesHeld, 9);
        Assert.Equal(0, Branded(held));
        RunTo(held.Ctx, 1.25);
        Assert.Null(held.Hero.CurrentCast);
        Assert.Equal(1, held.Hero.RunesHeld, 9);
        Assert.Equal(4, Branded(held));
    }

    [Fact]
    public void Luminous_Barriers_Record_Has_A_Held_Cast_Of_1_2_Seconds_And_2_Runes_On_4_Members()
    {
        var fight = Fight();
        Assert.True(Act(fight, "actions=luminous_barrier,hold=1,target_if=min:member.health.pct"));
        Assert.Equal(1.2, fight.Hero.CurrentCast!.EndTime.TotalSeconds, 3);
        RunTo(fight.Ctx, 1.25);
        Assert.Equal(1, fight.Hero.RunesHeld, 9);
        Assert.Equal(4, Shielded(fight));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Hold_Line_Waits_For_The_2_Runes_Of_Soulbrands_Record(bool bound)
    {
        var fight = Fight();
        fight.Hero.SpendRunes(2, fight.Ctx);
        Assert.False(Act(fight, "actions=soulbrand,hold=1", bound));
        Assert.Equal(1, fight.Hero.RunesHeld, 9);
        Assert.Equal(0, Branded(fight));
        fight.Hero.GainRunes(1, fight.Ctx);
        Assert.True(Act(fight, "actions=soulbrand,hold=1", bound));
        Assert.NotNull(fight.Hero.CurrentCast);

        var tapped = Fight();
        tapped.Hero.SpendRunes(2, tapped.Ctx);
        Assert.True(Act(tapped, "actions=soulbrand,hold=1\nactions+=/soulbrand"));
        Assert.Null(tapped.Hero.CurrentCast);
        Assert.Equal(0, tapped.Hero.RunesHeld, 9);
    }

    [Theory]
    [InlineData("actions=soulbrand,hold=1,if=execute_time>1", true)]
    [InlineData("actions=soulbrand,hold=1,if=execute_time<1", false)]
    [InlineData("actions=soulbrand,if=execute_time<1", true)]
    [InlineData("actions=soulbrand,if=execute_time>1", false)]
    public void Each_Line_Reads_The_1_2_Second_Cast_Time_Of_Its_Own_Version(string list, bool casts)
    {
        Assert.Equal(casts, Act(Fight(), list));
        Assert.Equal(casts, Act(Fight(), list, bound: false));
    }

    [Fact]
    public void A_Tap_After_A_Held_Cast_Is_A_Tap()
    {
        const string list = "actions=soulbrand,hold=1,if=!dot.soulbrand.ticking\nactions+=/soulbrand";
        var fight = Fight();
        var (ctx, hero) = fight;
        var program = AplParser.ParseScript(list).Bind(hero);

        Assert.True(program.TryAct(ctx));
        Assert.NotNull(hero.CurrentCast);
        Assert.False(hero.Soulbrand.Held);
        Assert.Equal(1, hero.Soulbrand.RuneCostNow(ctx));
        program.NextChange(ctx);
        RunTo(ctx, 2);
        Assert.Equal(4, Branded(fight));
        Assert.Equal(1, hero.RunesHeld, 9);

        Assert.True(program.TryAct(ctx));
        Assert.Null(hero.CurrentCast);
        Assert.Equal(0, hero.RunesHeld, 9);
        Assert.False(hero.Soulbrand.Held);
    }

    [Fact]
    public void A_Tap_After_A_Cancelled_Held_Cast_Is_A_Tap()
    {
        var fight = Fight();
        Assert.True(Act(fight, "actions=soulbrand,hold=1"));
        Assert.True(fight.Ctx.CancelCast(fight.Hero));
        Assert.False(fight.Hero.Soulbrand.Held);
        Assert.True(Act(fight, "actions=soulbrand"));
        Assert.Null(fight.Hero.CurrentCast);
        Assert.Equal(2, fight.Hero.RunesHeld, 9);
        Assert.Equal(1, Branded(fight));
    }

    [Theory]
    [InlineData("actions=luminous_barrier")]
    [InlineData("actions=luminous_barrier,hold=1")]
    public void Grand_Proliferation_Casts_Both_Versions_Instantly_On_4_Members_For_2_Runes(string list)
    {
        var fight = Fight(GrandProliferation.TalentId);
        fight.Hero.RunicProliferation.Execute(fight.Ctx, fight.Ctx.ActiveEnemies[0]);
        var runes = fight.Hero.RunesHeld;
        Assert.True(Act(fight, list));
        Assert.Null(fight.Hero.CurrentCast);
        Assert.Equal(runes - 2, fight.Hero.RunesHeld, 9);
        Assert.Equal(4, Shielded(fight));
    }

    [Fact]
    public void Hold_On_An_Ability_With_No_Held_Version_Has_No_Effect()
    {
        var plain = Fight();
        var held = Fight();
        Assert.True(Act(plain, "actions=dawnbreaker_orb"));
        Assert.True(Act(held, "actions=dawnbreaker_orb,hold=1"));
        Assert.Null(held.Hero.CurrentCast);
        Assert.False(held.Hero.DawnbreakerOrb.Held);
        Assert.True(held.Hero.DawnbreakerOrb.IsActive(held.Ctx.CurrentTime));
        Assert.True(plain.Hero.DawnbreakerOrb.IsActive(plain.Ctx.CurrentTime));
    }

    [Fact]
    public void A_Traced_Fight_Shows_The_2_Runes_A_Hold_Line_Waits_For_And_Casts_As_They_Arrive()
    {
        var trace = new MonteCarloSimulator(Build(), AplParser.ParseScript("actions=soulbrand,hold=1"))
            .TraceFight(0, SimTime.FromSeconds(60), FightSeeds.Of(1), 4);
        double Runes(AplDecision decision) => decision.State.Resources.Single(r => r.Name == RadiantRunes).Current;

        var waiting = trace.Decisions.Where(d => d.Steps.Any(s => s.Outcome == AplStepOutcome.NotReady)).ToList();
        Assert.NotEmpty(waiting);
        Assert.All(waiting, decision =>
        {
            Assert.InRange(Runes(decision), 0, 2);
            Assert.StartsWith("Soulbrand needs 2 Radiant Runes (have ", decision.Steps.Single().Refusal);
        });
        Assert.True(trace.Casts.Count >= 2);
        Assert.All(trace.Decisions.Where(d => Runes(d) >= 2), decision => Assert.Equal("Soulbrand", decision.Cast));
    }

    [Fact]
    public void Hold_Is_A_Keyword_On_A_Rune_Ability_And_A_Problem_On_Any_Other()
    {
        Assert.Equal(["luminous_barrier", "rune_of_renewal", "soulbrand"], Vocabulary.HoldAbilities.Order());
        Assert.Empty(AplVocabulary.For("Rime").HoldAbilities);

        const string text = "actions+=/soulbrand,hold=1\nactions+=/greater_heal,hold=1";
        var check = Vocabulary.CheckList(text);
        Assert.Null(check.Error);
        var holds = check.Tokens.Where(t => text.Substring(t.Start, t.Length) == AplActionLine.HoldKey).ToList();
        Assert.Equal([AplTokenKind.Keyword, AplTokenKind.Unknown], holds.Select(t => t.Kind));
        Assert.Equal([null, "Line 2: `greater_heal` has no held version; `hold` has no effect."], holds.Select(t => t.Problem));
    }

    [Fact]
    public void Hold_Completes_On_A_Rune_Ability_Alone()
    {
        List<string> Keys(string text) => ListEdits.Open(Vocabulary, text, text.Length, true)!.Items.Select(i => i.Text).ToList();

        Assert.Equal(AplActionLine.HoldKey, Keys("actions+=/soulbrand,")[^1]);
        Assert.DoesNotContain(AplActionLine.HoldKey, Keys("actions+=/greater_heal,"));
    }

    [Fact]
    public void The_Language_Server_Has_Holds_Token_Problem_And_Completion()
    {
        const string hero = "vigour=\"x\"\n";
        const string text = hero + "actions+=/soulbrand,hold=1\nactions+=/greater_heal,hold=1";
        var check = Language.Check(null, text)!;
        Assert.Contains(check.Tokens, t => t.Kind == AplTokenKind.Keyword && text.Substring(t.Start, t.Length) == AplActionLine.HoldKey);
        var diagnostic = SimcLanguageServer.Diagnostics(text, check).Single()!;
        Assert.Contains("`greater_heal` has no held version; `hold` has no effect.", (string)diagnostic["message"]!);
        Assert.Equal(2, (int)diagnostic["range"]!["start"]!["line"]!);

        const string partial = hero + "actions+=/soulbrand,ho";
        Assert.Equal([AplActionLine.HoldKey], Language.Complete(null, partial, partial.Length, true)!.Items.Select(i => i.Text));
    }

    [Fact]
    public void The_Syntax_Reference_Has_Hold() =>
        Assert.Single(AplActionOptions.All, option => option.Syntax == $"{AplActionLine.HoldKey}=1");
}
