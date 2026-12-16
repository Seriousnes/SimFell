using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Ardeos;
using FellowshipSim.Core.Heroes.Elarion;
using FellowshipSim.Core.Heroes.Gunde;
using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Mara;
using FellowshipSim.Core.Heroes.Meiko;
using FellowshipSim.Core.Heroes.Rime;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Heroes.Tariq;
using FellowshipSim.Core.Heroes.Vigour;
using FellowshipSim.Core.Heroes.Xavian;

namespace FellowshipSim.Core.Customization.ProtectiveEnchants;

public partial class TheWolf : ProtectiveEnchant
{
    public const int BuffEffectId = 2857;

    public const int HealEffectId = 2856;

    public const double BigIncomingDamageMultiplier = 0.85;

    public const double MediumIncomingDamageMultiplier = 0.88;

    public const double SmallIncomingDamageMultiplier = 0.9;

    public const double XSmallIncomingDamageMultiplier = 0.94;

    public const double BigMaxHealthHealShare = 0.3;

    public const double MediumMaxHealthHealShare = 0.25;

    public const double SmallMaxHealthHealShare = 0.2;

    public const double XSmallMaxHealthHealShare = 0.15;

    public readonly record struct Guile(double IncomingDamageMultiplier, double MaxHealthHealShare);

    public static readonly Guile Big = new(BigIncomingDamageMultiplier, BigMaxHealthHealShare);

    public static readonly Guile Medium = new(MediumIncomingDamageMultiplier, MediumMaxHealthHealShare);

    public static readonly Guile Small = new(SmallIncomingDamageMultiplier, SmallMaxHealthHealShare);

    public static readonly Guile XSmall = new(XSmallIncomingDamageMultiplier, XSmallMaxHealthHealShare);

    public static Guile? GuileOf(int heroId) => heroId switch
    {
        Meiko.HeroId or Rime.HeroId => Big,
        Mara.HeroId or Ardeos.HeroId or Gunde.HeroId or Tariq.HeroId => Medium,
        Helena.HeroId or Xavian.HeroId or Elarion.HeroId or Vigour.HeroId or Sylvie.HeroId => Small,
        Aeona.HeroId => XSmall,
        _ => null,
    };

    public static double? MultiplierOf(int heroId) => GuileOf(heroId)?.IncomingDamageMultiplier;

    public static AuraDef? BuffOf(int heroId) => MultiplierOf(heroId) is { } multiplier
        ? AuraDef.Effect("The Wolf's Guile", BuffEffectId, ProtectiveEnchantDuration,
            modifiers: StatModifier.More(StatType.IncomingDamageMultiplier, multiplier))
        : null;

    public override int Id => ProtectiveEnchantId;
    public override string Name => ProtectiveEnchantName;

    public override void Bind(Hero hero)
    {
        if (GuileOf(hero.Record.Id) is not { } guile || BuffOf(hero.Record.Id) is not { } buff) return;
        hero.Register(buff);
        if (TriggerAbilityIdOf(hero.Record.Id) is not { } triggerId)
        {
            hero.LoggedSituationalAuras.Add(buff);
            return;
        }
        var heal = new Heal(hero);
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (ability.Id != triggerId || hero.SimContext is not { } ctx) return;
            heal.HealHealthShare(ctx, ctx.HeroMember, guile.MaxHealthHealShare);
            hero.Auras.Apply(buff, now);
        };
    }

    private sealed class Heal(Hero owner) : Ability(owner, LogIds.Effect(HealEffectId), "The Wolf's Guile")
    {
        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
