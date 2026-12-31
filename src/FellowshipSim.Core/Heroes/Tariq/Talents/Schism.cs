using FellowshipSim.Core.Heroes.Tariq.Abilities;

namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public partial class Schism : Talent
{
    public const int MaxStacks = 2;
    public const int SkullCrusherEffectId = 1746;
    public const int HammerStormEffectId = 1747;
    public static readonly ProcKey SkullCrusherProcKey = ProcKey.Of("schism_skull_crusher");
    public static readonly ProcKey HammerStormProcKey = ProcKey.Of("schism_hammer_storm");

    public static readonly AuraDef SkullCrusherBuff = AuraDef.Tuned(t => AuraDef.Effect("Schism - Skull Crusher", SkullCrusherEffectId,
        maxStacks: t.Of<Tuning>().MaxStacks) with { IsProc = true });
    public static readonly AuraDef HammerStormBuff = AuraDef.Tuned(t => AuraDef.Effect("Schism - Hammer Storm", HammerStormEffectId,
        maxStacks: t.Of<Tuning>().MaxStacks) with { IsProc = true });

    private readonly ControlledRandomBool _skullCrusherStream = new();
    private readonly ControlledRandomBool _hammerStormStream = new();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        hero.FightBegun += _ =>
        {
            _skullCrusherStream.Reset();
            _hammerStormStream.Reset();
        };
        hero.OnCastResolving += cast =>
        {
            var buff = cast.Ability switch
            {
                SkullCrusher => SkullCrusherBuff,
                HammerStorm => HammerStormBuff,
                _ => null,
            };
            if (buff == null || !hero.Auras.HasAura(buff, cast.Time)) return;
            hero.Auras.ConsumeStack(buff, cast.Time);
            cast.DamageMultiplier *= buff.Id == SkullCrusherBuff.Id
                ? Tuned.TalentChanceIncreasedSpenderDamageHeavySingleTargetAttackDamageMultiplier
                : Tuned.TalentChanceIncreasedSpenderDamageAoeAttackDamageMultiplier;
        };
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (hero.SimContext is not { } ctx) return;
            if (ability is SkullCrusher && _skullCrusherStream.Roll(ctx, HammerStormProcKey, Tuned.ProcChance)) hero.Auras.Apply(HammerStormBuff, now);
            else if (ability is HammerStorm && _hammerStormStream.Roll(ctx, SkullCrusherProcKey, Tuned.ProcChance)) hero.Auras.Apply(SkullCrusherBuff, now);
        };
    }
}
