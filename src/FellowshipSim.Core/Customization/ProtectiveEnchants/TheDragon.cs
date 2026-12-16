using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Heroes.Helena;
using FellowshipSim.Core.Heroes.Meiko;
using FellowshipSim.Core.Heroes.Sylvie;
using FellowshipSim.Core.Heroes.Vigour;

namespace FellowshipSim.Core.Customization.ProtectiveEnchants;

public partial class TheDragon : ProtectiveEnchant
{
    public const int AbsorbEffectId = 2854;

    public const int AbilityId = 2074;

    public const double ConsumptionScaler = 0.5;

    public const double TankMaxHealthShare = 0.06;

    public const double DpsMaxHealthShare = 0.1;

    public const double HealerMaxHealthShare = 0.1;

    public const double AeonaMaxHealthShare = 0.06;

    public const double AeonaDuration = 8.0;

    public static double MaxHealthShareOf(GameHeroRecord record) => record.Id switch
    {
        Aeona.HeroId => AeonaMaxHealthShare,
        Helena.HeroId or Meiko.HeroId => TankMaxHealthShare,
        Vigour.HeroId or Sylvie.HeroId => HealerMaxHealthShare,
        _ => DpsMaxHealthShare,
    };

    public static double DurationOf(GameHeroRecord record) => record.Id == Aeona.HeroId ? AeonaDuration : ProtectiveEnchantDuration;

    public override int Id => ProtectiveEnchantId;
    public override string Name => ProtectiveEnchantName;

    public override void Bind(Hero hero)
    {
        if (TriggerAbilityIdOf(hero.Record.Id) is not { } triggerId) return;
        var share = MaxHealthShareOf(hero.Record);
        var duration = DurationOf(hero.Record);
        var source = new Embrace(hero);
        hero.OnCastCompleted += (ability, _, _) =>
        {
            if (ability.Id != triggerId || hero.SimContext is not { } ctx) return;
            var member = ctx.HeroMember;
            ctx.ApplyAbsorb(member, hero, AbsorbEffectId, share * member.Health.Max, duration, ConsumptionScaler, source);
        };
    }

    private sealed class Embrace(Hero owner) : Ability(owner, AbilityId, "The Dragon's Embrace")
    {
        public override void Execute(SimulationContext ctx, EnemyTarget target) { }
    }
}
