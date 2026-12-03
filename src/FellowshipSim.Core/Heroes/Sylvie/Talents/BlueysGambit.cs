namespace FellowshipSim.Core.Heroes.Sylvie.Talents;

/// <summary>
/// Talent 26: "While your Blue Flutterfly is following you, you take 5% reduced damage. While your Blue Flutterfly is following
/// another player, they take 5% reduced damage." Effect 2291 on Sylvie (from Fluttercall: Embrace) and effect 1422 on the
/// protected ally, each IncomingDamageMultiplier MultiplyCompound 0.95 (effect 1486's <c>BonusDamageReduction</c>).
/// </summary>
public partial class BlueysGambit : Talent
{
    public const double DamageTaken = 0.95;

    /// <summary>
    /// Effect 2291 on Sylvie. Game data: GE_Mosse_BlueButterfly_SelfBuff (1486, Fluttercall: Embrace) links it to its target
    /// under RequiredSourceTags Talents.Mosse.BlueFlutterfly.TargetBonus (CRLinkedEffectComponent), tested once as 1486
    /// becomes a new active effect (0x1450BEF10), and a removal of 1486 removes it (constructor defaults, 0x145030020). The
    /// 1486 of the pull comes from the butterfly passive in PossessedBy, before the TalentComponent grants the talent's tag in
    /// Restart (OnPossess 0x143DACCF0), so it has no 2291; the Embrace cast's 1486 has it (game-data-authority,
    /// game-data-binary). It has no log event (no icon or buff tag), so the aura has no log ID: the replay keeps the engine's. Combat logs, the 26 Sylvie slices of patch 0.5.1.0: no event of 1002291 in any. A Fluttercall: Embrace cast gives it and the pull does not:
    /// with the Blue Flutterfly on Sylvie from the pull and no Embrace cast her hits taken read the log's with no x0.95
    /// (J7Pxa8tqcnzAThCB fight 7, 107 hits; v8rhNxVc3PwDqzBA fight 4, 157 hits), and after the Embrace cast every hit reads the
    /// log's with it (T2qLPpmMkrAtJ9B1 fight 18 from 68.434 s, 345 hits; za2QymCwxMcqfH16 fight 20 from 62.815 s, 266 hits).
    /// </summary>
    public const int OnSylvieEffectId = 2291;

    public static readonly AuraDef OnSylvie = AuraDef.Internal(TalentName, 0, 1, StatModifier.More(StatType.IncomingDamageMultiplier, DamageTaken));
    public static readonly AuraDef OnAlly = AuraDef.Effect(TalentName, 1422, modifiers: StatModifier.More(StatType.IncomingDamageMultiplier, DamageTaken));

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        PartyMember? held = null;
        var protect = ((Sylvie)hero).Protect;
        protect.Moved += (ctx, member) =>
        {
            var now = ctx.CurrentTime;
            held?.Actor.Auras.Remove(OnAlly, now);
            held = member;
            if (member == null) return;
            hero.Auras.Remove(OnSylvie, now);
            member.Actor.Auras.Apply(OnAlly, now);
        };
        protect.Recalled += ctx => hero.Auras.Apply(OnSylvie, ctx.CurrentTime);
    }
}
