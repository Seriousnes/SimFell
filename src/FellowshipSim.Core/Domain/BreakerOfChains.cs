namespace FellowshipSim.Core.Domain;

public static class BreakerOfChains
{
    public const int EffectId = 2122;

    public static readonly ProcKey InRangeKey = ProcKey.Of("Slavebind Totem in range");

    public static readonly AuraDef Buff = CreatureEffectAuras.AuraOf(
        SlavebindTotemGameCreature.Abilities.SelectMany(slot => slot.Applies).Single(effect => effect.Id == EffectId))!;

    public static void OnEnemyDefeated(Hero hero, SimulationContext ctx, EnemyTarget enemy)
    {
        if (enemy.CreatureId != SlavebindTotemGameCreature.ID) return;
        var share = ctx.BreakerOfChainsShare;
        if (share >= 1 || share > 0 && ctx.Outcomes.RollProc(InRangeKey, share, ctx, enemy)) hero.Auras.Apply(Buff, ctx.CurrentTime);
    }
}
