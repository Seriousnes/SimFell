using System.Globalization;
using FellowshipSim.Core.Customization;
using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine.Ranking;

public sealed class RankingView
{
    public const string BaseLabel = "Current build";

    public const string TieText = "Tie with the best";

    public const string AssumptionsText = "Expected gain is per drop, and the chance of a gain is per run. Both assume that items of one rarity have equal weights, that rolls are independent, " +
        "that a run can drop an item again, and that a Low roll has the low item level and a High roll the high one. The game's server picks the items, so the game data does not have these rules.";

    public const string NoChangeText = "No change of the kinds checked has a gain above its margin of error.";

    public const string RandomRerollText = "Random reroll";

    public const string MinusSign = "−";

    private const double MostChanceShown = 0.999;

    private readonly CultureInfo _culture;

    public RankingView(SavedRanking ranking, CharacterBuild worn, CultureInfo culture)
    {
        Ranking = ranking;
        Worn = worn;
        _culture = culture;
        Lines = RankingGroups.Lines(ranking, worn);
        Best = Lines.FirstOrDefault() is { } first && (IsCustomizations || Gain(first.Result) > 0) && (!IsBag || Verdict(first.Result) > 0) ? first : null;
        BestBuild = Best?.Row.Change.ApplyTo(worn);
        Ties = Best != null ? Lines.Count(l => l.TiesTheBest) : IsBag ? Lines.Count(l => RankComparison.Tie(l.Result, Base)) : 0;
        Better = Lines.Count(l => Verdict(l.Result) > 0);
    }

    public SavedRanking Ranking { get; }

    public CharacterBuild Worn { get; }

    public IReadOnlyList<RankingLine> Lines { get; }

    public RankingLine? Best { get; }

    public CharacterBuild? BestBuild { get; }

    public int Ties { get; }

    public int Better { get; }

    public bool IsBag => Ranking.Kind == RankingKind.BestInBag;

    public bool IsCustomizations => Ranking.Customizations != null;

    public RankRow Base => Ranking.Result.Base;

    public RankFocus Focus => Ranking.Focus;

    public string Unit => Focus.Measure == RankMeasure.Balance ? Focus.Name : RankFocus.UnitOf(Focus.Measure);

    public bool LowerIsBetter => RankFocus.LowerIsBetter(Focus.Measure);

    public string? UnitTip => Focus.Measure switch
    {
        RankMeasure.Ehrps => "External healing required a second. Lower is better.",
        RankMeasure.Hps => "The hero's healing and absorbs a second",
        RankMeasure.Balance => $"The balance score, {MeanText(FightScale.WornBalance)} for the current build. {BalanceText}",
        _ => null,
    };

    public string BalanceText => Focus.Survival == RankMeasure.Ehrps
        ? $"A gain is the mean of the DPS gain and the fall of EHRPS in percent of the {(Ranking.Result.BaseDtps is { } taken ? $"{NumberText(taken)} damage" : "damage")} taken a second."
        : "A gain is the mean of the DPS gain and the HPS gain.";

    public string? FocusText => Focus.Survival == null ? null : $"Focus: {Focus.Name}.{(Focus.Measure == RankMeasure.Balance ? $" {BalanceText}" : "")}";

    public string BaseText => IsBalance
        ? string.Join(", ", Focus.OtherMeasures.Select(m => $"{NumberText(MeanOf(Base, m)!.Mean)} {RankFocus.UnitOf(m)}"))
        : $"{MeanText(Base.Mean)} {Unit}";

    public string BaseMarginText => IsBalance
        ? string.Join(", ", Focus.OtherMeasures.Select(m => $"± {NumberText(MeanOf(Base, m)!.Margin)}"))
        : $"± {MeanText(Base.Margin)}";

    public string MeanText(double mean) => mean.ToString(IsBalance ? "N2" : "N0", _culture);

    public string BestText => Best?.Row.Label ?? (IsBag ? "the gear worn" : "nothing beat the current build");

    public string TiesLabel => IsBag && Best == null ? "Ties of the gear worn" : "Ties with the best";

    public string BetterText => $"{Better} of {NumberText(Lines.Count + Ranking.LeftOutRows)}";

    public string WornIsBestText => $"The gear worn is the best of the bag{(Ties > 0 ? $", with {Ties} {(Ties == 1 ? "tie" : "ties")} below" : "")}.";

    public string? LeftOutText => Ranking.LeftOutRows > 0
        ? $"The best {NumberText(Lines.Count)} rows are here. {NumberText(Ranking.LeftOutRows)} more ranked below them."
        : null;

    public IReadOnlyList<RankingGroup> Groups(RankingGrouping grouping) => Ranking.Kind switch
    {
        RankingKind.Droptimizer => RankingGroups.By(grouping, Lines, Ranking.Drops),
        RankingKind.BestInBag => RankingGroups.OfBag(Ranking, Lines),
        _ => [new RankingGroup(null, Lines)],
    };

    public double Gain(RankRow row) => RankComparison.Gain(Ranking.Measure, row, Base);

    public double Margin(RankRow row) => RankComparison.Margin(row, Base);

    public int Verdict(RankRow row) => RankComparison.Verdict(Ranking.Measure, row, Base);

    public double Percent(double amount) => PercentOf(amount, Base);

    public string GainText(RankRow row) => Signed(Percent(Gain(row)));

    public string MarginText(RankRow row) => Unsigned(Percent(Margin(row)));

    public string GainText(CustomizationStep step) => Signed(PercentOf(RankComparison.Gain(Ranking.Measure, step.After, step.Before), step.Before));

    public string MarginText(CustomizationStep step) => Unsigned(PercentOf(RankComparison.Margin(step.After, step.Before), step.Before));

    public RankGain? GainOf(RankRow row, RankMeasure measure) => GainOf(row, Base, measure);

    public RankGain? GainOf(CustomizationStep step, RankMeasure measure) => GainOf(step.After, step.Before, measure);

    public string GainText(RankGain gain) => Signed(gain.Percent);

    public string MarginText(RankGain gain) => Unsigned(gain.MarginPercent);

    public string ExpectedGainText(DungeonGain gain) => Signed(Percent(gain.ExpectedGain));

    public string ChanceText(DungeonGain gain) =>
        (gain.Chance is > MostChanceShown and < 1 ? "> " : "") + (gain.Chance < 1 ? Math.Min(gain.Chance, MostChanceShown) : gain.Chance).ToString("0.#%", _culture);

    public string? NotOfferedText(DungeonGain gain) => gain.Offered ? null : $"not at {Ranking.Drops!.Run.Title}";

    public static string VerdictText(int verdict) => verdict switch { > 0 => "Better", < 0 => "Worse", _ => "Too close to call" };

    public string VerdictText(RankRow row) => VerdictText(Verdict(row));

    public string VerdictTip(RankRow row) =>
        $"{MeanText(row.Mean)} {Unit} against {MeanText(Base.Mean)}. Chance alone could move the difference by up to {MeanText(Margin(row))}{(IsBalance ? "" : $" {Unit}")} over {NumberText(row.Fights)} fights.{OtherGainsText(row)}";

    public string GroupText(RankingGroup group)
    {
        if (IsBag) return RankingCount.Combinations(group.Lines.Count, _culture);
        if (group.Lines.Count == 0) return "no candidate";
        var better = group.Lines.Count(l => Verdict(l.Result) > 0);
        return $"{GainText(group.Lines[0].Result)} best · {better} of {group.Lines.Count} better";
    }

    public GearItem? ItemOf(GearPiece piece) => GearItem.Find(Worn.Hero, piece.ItemId);

    public string ReplacedText(GearPiece piece)
    {
        if (Worn.Gear.FirstOrDefault(p => p.Slot == piece.Slot) is not { } worn || ItemOf(worn) is not { } item) return "Empty slot";
        var name = item.WeaponPower is { } power ? $"{item.Name}, {power}" : item.Name;
        if (!item.IsTopDrop(worn.ItemLevel, worn.Rarity)) name = $"{name}, {worn.Rarity} {worn.ItemLevel}";
        return worn.Tempers < item.MaxTempersAt(worn.ItemLevel, worn.Rarity) ? $"{name} ({RankingCount.Tempers(worn.Tempers, _culture)})" : name;
    }

    public string PieceText(GearPiece piece) =>
        $"{GearSlots.Label(piece.Slot)}{(ItemOf(piece)?.IsTopDrop(piece.ItemLevel, piece.Rarity) == false ? $", {piece.Rarity} {piece.ItemLevel}" : "")}, for {ReplacedText(piece)}";

    public string SlotsText(RankingLine line) => string.Join(", ", line.Pieces.Select(p => GearSlots.Label(p.Slot)));

    public IReadOnlyList<string> ChangeTexts(SavedRankingRow row) =>
    [
        .. row.Removed.Count > 0 ? [$"Removes {ModifiersText(row.Removed)}"] : Array.Empty<string>(),
        .. row.Change.ProtectiveEnchantIds is { Count: 0 } ? [$"Removes the protective enchants: a necklace has them from item level {GameGearData.NecklaceTreeItemLevel}"] : Array.Empty<string>(),
        .. row.Added.Count > 0 ? [$"Adds {ModifiersText(row.Added)}"] : Array.Empty<string>(),
    ];

    public string DropsText => Ranking.Drops is { } drops
        ? $"Drops of {drops.Run.Title}{(drops.Run.RaisesTheLowestSlot ? $", {drops.Run.CasualRarity}" : "")}. {DropTempersText}"
        : DropTempersText;

    public string? BagText => Ranking.Bag is { } bag
        ? $"{RankingCount.Combinations(bag.Combinations, _culture)}, {NumberText(bag.Distinct)} with different stats, {(bag.Screen is { } screen ? ScreenText(screen) : $"{NumberText(bag.Simmed)} simmed against the gear worn.")}"
        : null;

    public IReadOnlyList<string> StageTexts => [.. Ranking.Result.Stages.Select((stage, i) =>
        $"{StageText(stage, i + 1)}: {RankingCount.Candidates(stage.Candidates, _culture)}, {NumberText(stage.Fights)} fights{(stage.SurvivorLimitReached ? $", the best {NumberText(stage.Survivors)} kept" : "")}.")];

    private string StageText(RankStageReport stage, int number)
    {
        var error = stage.TargetError is > 0 and var percent ? percent.ToString("0.##", _culture) : null;
        if (stage.Precision is { } precision) return $"{RankPrecisions.StageTextOf(precision)}{(error == null ? "" : $" (±{error}%)")}";
        return $"Stage {number}{(error == null ? "" : $", to {error}%")}";
    }

    public string? RoundsText => Ranking.Customizations is { } changes
        ? $"{RankingCount.Rounds(changes.Rounds, _culture)}. The gain of the whole change is from {NumberText(Base.Fights)} fights of the current build, apart from the fights of the rounds."
        : null;

    public string? CostText(CustomizationStep step) => step.Cost is { } cost ? CostText(cost) : null;

    public string CostText(CustomizationCost cost)
    {
        var parts = new List<string> { $"{NumberText(cost.Gold)} gold" };
        if (cost.EternalSouldust > 0) parts.Add($"{cost.EternalSouldust} Eternal Souldust");
        if (cost.EternalGodstone > 0) parts.Add($"{cost.EternalGodstone} Eternal Godstone");
        if (cost.EternalAether > 0) parts.Add($"{cost.EternalAether} Eternal Aether");
        return string.Join(", ", parts);
    }

    public static string RerollText(TreeReroll reroll) => reroll == TreeReroll.Necklace ? "Necklace attunement tree" : "Weapon attunement tree";

    public string NumberText(double value) => value.ToString("N0", _culture);

    public SimProfile ProfileOf(SimcProfile worn, RankingLine? line) =>
        new(line == null ? worn : worn with { Build = line.Row.Change.ApplyTo(worn.Build) }, Ranking.Settings with { Seeds = null });

    private bool IsBalance => Focus.Measure == RankMeasure.Balance;

    private string OtherGainsText(RankRow row) => string.Concat(Focus.OtherMeasures.Select(m => GainOf(row, m) is { } gain
        ? $" {RankFocus.UnitOf(m)} gain {GainText(gain)} ± {MarginText(gain)}."
        : ""));

    private RankGain? GainOf(RankRow row, RankRow against, RankMeasure measure)
    {
        if (measure == Focus.Measure) return new(measure, PercentOf(RankComparison.Gain(measure, row, against), against), PercentOf(RankComparison.Margin(row, against), against));
        if (MeanOf(row, measure) is not { GainMargin: { } margin } own || MeanOf(against, measure) is not { } worn) return null;
        var gain = RankFocus.LowerIsBetter(measure) ? worn.Mean - own.Mean : own.Mean - worn.Mean;
        return new(measure, PercentOf(gain, worn.Mean), PercentOf(margin, worn.Mean));
    }

    private static MeasuredMean? MeanOf(RankRow row, RankMeasure measure) => measure == RankMeasure.Dps ? row.Dps : row.Survival;

    private string DropTempersText => Ranking.Settings.DropTempers is { } tempers
        ? $"The drops have {RankingCount.Tempers(tempers, _culture)}, or their most."
        : "The drops have their most tempers.";

    private string ScreenText(ScreenCounts screen) =>
        $"{NumberText(screen.Sampled + screen.Checked)} simmed for a fit of {(IsBalance ? $"the {RankFocus.BalanceUnit}" : Unit)} to stats. The fit's error is {screen.ErrorPercent.ToString("0.00", _culture)}%. It picked {NumberText(screen.Picked)} to sim against the gear worn.";

    private string ModifiersText(IReadOnlyList<ModifierChange> changes) =>
        string.Join(", ", changes.Select(c => CustomizationNames.Counted(ModifierNames.Of(Worn.Hero, c.Modifier), c.Count)));

    private static double PercentOf(double amount, RankRow against) => PercentOf(amount, against.Mean);

    private static double PercentOf(double amount, double against) => against > 0 ? amount / against * Percentage.PerFraction : 0;

    private string Signed(double percent) => (percent >= 0 ? "+" : MinusSign) + Unsigned(Math.Abs(percent));

    private string Unsigned(double percent) => percent.ToString("0.00", _culture) + "%";
}
