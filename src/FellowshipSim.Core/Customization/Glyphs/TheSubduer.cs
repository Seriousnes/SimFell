namespace FellowshipSim.Core.Customization.Glyphs;

public partial class TheSubduer : Glyph
{
    public const double LowHealthThreshold = 0.30;
    public const double MajorCooldownSecondsPerReduction = 60.0;
    public const double MaxCooldownReductionSeconds = 15.0;

    public override int Id => GlyphId;
    public override string Name => GlyphName;

    public override void Bind(Hero hero)
    {
        var multiplier = ForRank(Tuned.DamageBonusAgainstLowHealthEnemiesByRank);
        hero.TargetDamageMultipliers.Add((target, _) => target.HealthFraction <= Tuned.LowHealthThreshold ? multiplier : 1.0);

        var reduction = ForRank(Tuned.CooldownValueReductionByRank);
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (ability.Category != AbilityCategory.Major || LongestControlCooldown(hero, now) is not { } control) return;
            var seconds = Math.Min(Tuned.MaxCooldownReductionSeconds, ability.BaseCooldownSeconds / Tuned.MajorCooldownSecondsPerReduction * reduction);
            hero.ReduceCooldown(control, SimTime.FromSeconds(seconds), now);
        };
    }

    private static Ability? LongestControlCooldown(Hero hero, SimTime now) => hero.Abilities
        .Where(ability => ability.Category == AbilityCategory.Control && hero.GetCooldownRemains(ability, now) > 0.0)
        .MaxBy(ability => hero.GetCooldownRemains(ability, now));
}
