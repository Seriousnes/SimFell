using FellowshipSim.Core.Heroes.Tariq.Abilities;

namespace FellowshipSim.Core.Heroes.Tariq.Talents;

public partial class AceOfSpades : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("ace_of_spades");

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        if (hero.GetAbility<ChainLightning>() is not { } chainLightning) return;
        chainLightning.SetCharges(Tuned.ChargedMaxCharges);
        var ppm = new RealPpm(ProcKey, Tuned.PPMChance);
        var freeChain = new FreeChainLightning(hero, chainLightning, this, Tuned.ActivationToLightningDelay);

        void Roll(in DamageContext hit)
        {
            if (hit.SimContext is not { } ctx || hit.Target is not { } target) return;
            if (ppm.Roll(hero, ctx, target)) freeChain.Cast(ctx, target);
        }

        Ability?[] spenders = [hero.GetAbility<SkullCrusher>(), hero.GetAbility<HammerStorm>()];
        foreach (var spender in spenders.OfType<Ability>())
        {
            spender.Hit += (in hit) =>
            {
                if (hit.AbilityTallyName == spender.TallyName) Roll(in hit);
            };
        }
        hero.OnDamageDealtBy(Sledgehammer.DamageId, Roll);
    }
}
