namespace FellowshipSim.Core.Customization.Glyphs;

public partial class TheMonarch : Glyph
{
    public override int Id => GlyphId;
    public override string Name => GlyphName;

    public override void Bind(Hero hero)
    {
        var acceleration = ForRank(Tuned.CooldownAccelerationByRank);
        var bonusPerPercent = Tuned.BonusIncreasePerHasteInPercentage / Percentage.PerFraction;
        hero.CooldownAccelerations.Add((ability, now) =>
            ability.Category == AbilityCategory.Major
                ? acceleration + bonusPerPercent * Math.Min(hero.GetHaste(now), Tuned.HasteThreshold) * Percentage.PerFraction
                : 0.0);
    }
}
