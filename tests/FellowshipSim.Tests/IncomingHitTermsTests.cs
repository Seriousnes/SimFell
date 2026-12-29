using FellowshipSim.Core.Domain;
using FellowshipSim.Engine.Replay;

namespace FellowshipSim.Tests;

public class IncomingHitTermsTests
{
    [Fact]
    public void A_Creature_Ability_Takes_Its_Hits_School_And_Preset_And_Another_ID_The_Logs_Rule()
    {
        var attack = IncomingHitTerms.CreatureHitOf(2196);
        Assert.NotNull(attack);
        var attackTerms = IncomingHitTerms.Of(attack!);
        Assert.Equal(attack!.School ?? DamageSchool.Physical, attackTerms.School);
        Assert.Equal(attack.TargetFlags, attackTerms.Flags);
        Assert.Equal(attack.Preset!.Flags, attack.TargetFlags);
        Assert.Equal(3047, IncomingHitTerms.CreatureHitOf(1003047)!.EffectId);

        var unknown = new LogHitTaken { AbilityId = 999901, AbilityType = IncomingHitTerms.MagicAbilityType, HitType = 1 };
        var known = new LogHitTaken { AbilityId = 2196, AbilityType = 1, HitType = 1 };
        var fallbacks = 0;
        var terms = IncomingHitTerms.For([unknown, known], _ => fallbacks++);
        var unknownTerms = terms(unknown);
        Assert.Equal(DamageSchool.Magic, unknownTerms.School);
        Assert.Equal(EffectCalculationFlags.IncomingMultipliers | EffectCalculationFlags.MagicDamageReduction
            | EffectCalculationFlags.MagicalIncomingDamageMultiplier, unknownTerms.Flags);
        Assert.Equal(IncomingHitTerms.Of(attack), terms(known));
        Assert.Equal(1, fallbacks);
    }

    [Fact]
    public void Thorns_Takes_The_Reflect_Damage_Effects_Preset()
    {
        var thorns = new LogHitTaken { AbilityId = IncomingHitTerms.ThornsAbilityId, AbilityType = 1, HitType = 1 };
        var fallbacks = 0;
        var terms = IncomingHitTerms.For([thorns], _ => fallbacks++);
        Assert.Equal(2212, IncomingHitTerms.ThornsAbilityId);
        var thornsTerms = terms(thorns);
        Assert.Equal(DamageSchool.Physical, thornsTerms.School);
        Assert.Equal(EffectCalculationFlags.Block | EffectCalculationFlags.Armor
            | EffectCalculationFlags.DifficultyMultipliers | EffectCalculationFlags.IncomingMultipliers
            | EffectCalculationFlags.PhysicalDamageReduction | EffectCalculationFlags.PhysicalIncomingDamageMultiplier, thornsTerms.Flags);
        Assert.Equal(0, fallbacks);
    }

    [Fact]
    public void A_Logged_Ability_ID_Is_The_Hit_That_Logs_Under_No_ID_Of_Its_Own()
    {
        Assert.Equal(909, IncomingHitTerms.CreatureHitOf(749)!.EffectId);
        Assert.Equal("EnemyMagicalArea", IncomingHitTerms.CreatureHitOf(749)!.CalculationPreset);
        Assert.Equal(908, IncomingHitTerms.CreatureHitOf(1000908)!.EffectId);
        Assert.Equal(2911, IncomingHitTerms.CreatureHitOf(2111, new HashSet<int> { 2111, 1002909 })!.EffectId);
        Assert.Equal(2911, IncomingHitTerms.CreatureHitOf(2111)!.EffectId);
        Assert.Equal(2909, IncomingHitTerms.CreatureHitOf(1002909)!.EffectId);
        Assert.Equal(2942, IncomingHitTerms.CreatureHitOf(2125)!.EffectId);
        var (school, flags) = IncomingHitTerms.Of(IncomingHitTerms.CreatureHitOf(749)!);
        Assert.Equal(DamageSchool.Magic, school);
        Assert.NotEqual(EffectCalculationFlags.None, flags & EffectCalculationFlags.Avoidance);
        Assert.NotEqual(EffectCalculationFlags.None, flags & EffectCalculationFlags.AoeMultiplier);
    }

    private const EffectCalculationFlags Magic = EffectCalculationFlags.IncomingMultipliers | EffectCalculationFlags.MagicDamageReduction
        | EffectCalculationFlags.MagicalIncomingDamageMultiplier;

    private const EffectCalculationFlags Physical = EffectCalculationFlags.Armor | EffectCalculationFlags.IncomingMultipliers
        | EffectCalculationFlags.PhysicalDamageReduction | EffectCalculationFlags.PhysicalIncomingDamageMultiplier;

    private const EffectCalculationFlags Area = EffectCalculationFlags.Avoidance | EffectCalculationFlags.AoeMultiplier | EffectCalculationFlags.DifficultyMultipliers;

    [Theory]
    [InlineData(1000007, DamageSchool.Physical, EffectCalculationFlags.None)]
    [InlineData(1000150, DamageSchool.Magic, EffectCalculationFlags.None)]
    [InlineData(1000144, DamageSchool.Magic, Magic)]
    [InlineData(1002135, DamageSchool.Physical, Physical)]
    [InlineData(148, DamageSchool.Magic, Magic | EffectCalculationFlags.DifficultyMultipliers)]
    [InlineData(1946, DamageSchool.Magic, Magic | EffectCalculationFlags.DifficultyMultipliers)]
    [InlineData(457, DamageSchool.Magic, Magic | Area)]
    [InlineData(1429, DamageSchool.Magic, Magic | Area)]
    [InlineData(1000051, DamageSchool.Magic, Magic | Area)]
    [InlineData(1000846, DamageSchool.Magic, Magic | Area)]
    [InlineData(1002994, DamageSchool.Physical, Magic | Area)]
    [InlineData(539, DamageSchool.Physical, Physical | Area)]
    public void A_Logged_Effect_Of_No_Creature_Slot_Takes_Its_Records_School_And_Preset(int logId, DamageSchool school, EffectCalculationFlags flags)
    {
        var hit = new LogHitTaken { AbilityId = logId, AbilityType = 1, HitType = 1 };
        var fallbacks = 0;
        Assert.Equal(new HitTerms(school, flags), IncomingHitTerms.For([hit], _ => fallbacks++)(hit));
        Assert.Equal(0, fallbacks);
    }

    [Fact]
    public void A_Logged_Shatterstrike_Is_Effect_924_And_922_On_A_Player_With_Frozen()
    {
        Assert.Equal(924, IncomingHitTerms.CreatureHitOf(756)!.EffectId);
        Assert.Equal(922, IncomingHitTerms.CreatureHitOf(756, frozenTarget: true)!.EffectId);
        var script = new ReplayScript { Player = new() { Id = 4 } };
        ReplayCommand Frozen(double time, LogAuraType type, int target) => new()
        {
            Time = time, Kind = CommandKind.ExternalAura, AuraEventType = type, AbilityId = 1000920, Target = new UnitRef(target, 1),
        };
        script.Commands.AddRange([Frozen(10.0, LogAuraType.ApplyDebuff, 4), Frozen(13.0, LogAuraType.RemoveDebuff, 4),
            Frozen(20.0, LogAuraType.ApplyDebuff, 5), Frozen(30.0, LogAuraType.ApplyDebuff, 4)]);
        var spans = Shatterstrike.FrozenSpans(script);
        Assert.Equal([new TimeWindow(10.0, 13.0), new TimeWindow(30.0, 36.0)], spans);
        LogHitTaken Hit(double time) => new() { Time = time, AbilityId = 756, AbilityType = IncomingHitTerms.MagicAbilityType, HitType = 1 };
        var terms = IncomingHitTerms.For([Hit(9.9), Hit(12.0)], frozenSpans: spans);
        var magicPair = EffectCalculationFlags.MagicDamageReduction | EffectCalculationFlags.MagicalIncomingDamageMultiplier;
        Assert.Equal(magicPair, terms(Hit(9.9)).Flags & magicPair);
        Assert.Equal(EffectCalculationFlags.None, terms(Hit(12.0)).Flags & magicPair);
        Assert.Equal(magicPair, terms(Hit(13.0)).Flags & magicPair);
        Assert.Equal(magicPair, terms(Hit(20.5)).Flags & magicPair);
        Assert.Equal(DamageSchool.Magic, terms(Hit(12.0)).School);
    }

    [Fact]
    public void A_Magic_Hit_Of_A_Physical_Preset_Takes_No_School_Pair()
    {
        var tide = IncomingHitTerms.CreatureHitOf(598)!;
        Assert.Equal(716, tide.EffectId);
        var (school, flags) = IncomingHitTerms.Of(tide);
        Assert.Equal(DamageSchool.Magic, school);
        Assert.Equal(EffectCalculationFlags.None, flags & (EffectCalculationFlags.MagicDamageReduction | EffectCalculationFlags.MagicalIncomingDamageMultiplier));
        Assert.Equal(EffectCalculationFlags.Armor | EffectCalculationFlags.Avoidance | EffectCalculationFlags.AoeMultiplier
            | EffectCalculationFlags.IncomingMultipliers, flags & (EffectCalculationFlags.Armor | EffectCalculationFlags.Avoidance
            | EffectCalculationFlags.AoeMultiplier | EffectCalculationFlags.IncomingMultipliers));
    }
}
