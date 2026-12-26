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

    public const string OrderText = "Rows that reached a later stage are first. The rows of one stage are in the order of their gain";

    public const string FewestChangesText = "Prefer the fewest changed pieces among ties";

    public const string StageTitle = "Stage";

    public const string FromBestTitle = "From best";

    private readonly CultureInfo _culture;

    private readonly bool _preferFewestChanges;

    private readonly IReadOnlyDictionary<RankMeasure, GainScale> _rowScales;

    private readonly IReadOnlyDictionary<RankMeasure, GainScale> _stepScales;

    private readonly GainScale _fromBestScale;

    private readonly GainScale _dungeonScale;

    public RankingView(SavedRanking ranking, CharacterBuild worn, CultureInfo culture, bool preferFewestChanges = true)
    {
        _preferFewestChanges = preferFewestChanges;
        Ranking = ranking;
        Worn = worn;
        _culture = culture;
        Lines = RankingGroups.Lines(ranking, worn);
        Best = Lines.FirstOrDefault() is { } first && (IsCustomizations || Gain(first.Result) > 0) && (!IsBag || Verdict(first.Result) > 0) ? PickOf(first) : null;
        BestBuild = Best?.Row.Change.ApplyTo(worn);
        Ties = Best != null ? Lines.Count(l => l.TiesTheBest) : IsBag ? Lines.Count(l => RankComparison.Tie(l.Result, Base)) : 0;
        Better = Lines.Count(l => Verdict(l.Result) > 0);
        var measures = Focus.OtherMeasures.Prepend(Focus.Measure).ToList();
        _rowScales = measures.ToDictionary(m => m, m => GainScale.Of(Lines.Select(l => GainOf(l.Result, m)).OfType<RankGain>()));
        _stepScales = measures.ToDictionary(m => m, m => GainScale.Of((ranking.Customizations?.Steps ?? []).Select(s => GainOf(s, m)).OfType<RankGain>()));
        _fromBestScale = GainScale.Of(Lines.Select(l => l.Result).Append(Base).Select(FromBest).OfType<RankGain>());
        _dungeonScale = GainScale.Of((ranking.Drops?.Dungeons ?? []).Select(ExpectedGainOf));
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

    public string GainTitle => Focus.Survival == null ? "Gain" : GainTitleOf(Focus.Measure);

    public string ExpectedGainTitle => $"Expected {GainWordOf(Focus.Measure)}";

    public string WholeGainTitle => $"Whole {GainWordOf(Focus.Measure)}";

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

    public string BaseText => string.Join(", ", ValuesOf(Base).Select(v => $"{v.Mean} {v.Unit}"));

    public string BaseMarginText => string.Join(", ", ValuesOf(Base).Select(v => $"± {v.Margin}"));

    public IReadOnlyList<RankValue> ValuesOf(RankRow row) => row is { Dps: { } dps, Survival: { } survival } && Focus.Survival is { } measure
        ? [ValueOf(dps, RankMeasure.Dps), ValueOf(survival, measure)]
        : [new RankValue(Unit, MeanText(row.Mean), MeanText(row.Margin))];

    public string MeanText(double mean) => mean.ToString(IsBalance ? "N2" : "N0", _culture);

    public string BestText => Best?.Row.Label ?? (IsBag ? "the gear worn" : "nothing beat the current build");

    public string TiesLabel => IsBag && Best == null ? "Ties of the gear worn" : "Ties with the best";

    public string BetterText => $"{(Ranking.LeftOutRows > 0 && Better > 0 ? "At least " : "")}{NumberText(Better)} of {NumberText(Lines.Count + Ranking.LeftOutRows)}";

    public string WornIsBestText => $"The gear worn is the best of the bag{(Ties > 0 ? $", with {Ties} {(Ties == 1 ? "tie" : "ties")} below" : "")}.";

    public string? PreferredText => Best is { Place: > 1 } best && Lines[0].Pieces.Count is var most
        ? $"This gear ties with row 1 and has {ChangedText(best.Pieces.Count)}. Row 1 has {ChangedText(most)}."
        : null;

    public string? LeftOutText => Ranking.LeftOutRows > 0
        ? $"The best {NumberText(Lines.Count)} of {NumberText(Lines.Count + Ranking.LeftOutRows)} rows are here."
        : null;

    public IReadOnlyList<RankingGroup> Groups(RankingGrouping grouping)
    {
        if (!IsBag)
        {
            return [.. (Ranking.Kind == RankingKind.Droptimizer ? RankingGroups.By(grouping, Lines, Ranking.Drops) : [new RankingGroup(null, Lines)])
                .Select(g => g.Lines.Count == 0 ? g : g with { CurrentBuildAt = PlaceOfCurrentBuildIn(g.Lines) })];
        }
        var groups = RankingGroups.OfBag(Ranking, Lines, _preferFewestChanges);
        if (Best == null) return groups;
        var last = groups.Count - 1;
        return [.. groups.Select((g, i) => i == last ? g with { CurrentBuildAt = i == 0 ? g.Lines.Count : PlaceOfCurrentBuildIn(g.Lines) } : g)];
    }

    public double Gain(RankRow row) => RankComparison.Gain(Ranking.Measure, row, Base);

    public double Margin(RankRow row) => RankComparison.Margin(row, Base);

    public int Verdict(RankRow row) => RankComparison.Verdict(Ranking.Measure, row, Base);

    public double Percent(double amount) => PercentOf(amount, Base);

    public string GainText(RankRow row) => GainText(GainOf(row));

    public string MarginText(RankRow row) => Unsigned(Percent(Margin(row)));

    public string GainText(CustomizationStep step) => GainText(GainOf(step));

    public string MarginText(CustomizationStep step) => Unsigned(PercentOf(RankComparison.Margin(step.After, step.Before), step.Before));

    public RankGain GainOf(RankRow row) => GainOf(row, Base);

    public RankGain GainOf(CustomizationStep step) => GainOf(step.After, step.Before);

    public RankGain? GainOf(RankRow row, RankMeasure measure) => GainOf(row, Base, measure);

    public RankGain? GainOf(CustomizationStep step, RankMeasure measure) => GainOf(step.After, step.Before, measure);

    public IReadOnlyList<RankGain> OtherGainsOf(RankRow row) => [.. Focus.OtherMeasures.Select(m => GainOf(row, m)).OfType<RankGain>()];

    public IReadOnlyList<RankGain> OtherGainsOf(CustomizationStep step) => [.. Focus.OtherMeasures.Select(m => GainOf(step, m)).OfType<RankGain>()];

    public RankGain? LossOf(RankRow row) => Verdict(row) > 0 ? LossOf(OtherGainsOf(row)) : null;

    public RankGain? LossOf(CustomizationStep step) => LossOf(OtherGainsOf(step));

    public string? LossText(RankRow row) => LossOf(row) is { } loss ? LossText(loss) : null;

    public string LossText(RankGain loss) => $"{GainText(loss)} {RankFocus.UnitOf(loss.Measure)}";

    public string? RowStyle(RankGain gain) => _rowScales[gain.Measure].StyleOf(gain);

    public string? StepStyle(RankGain gain) => _stepScales[gain.Measure].StyleOf(gain);

    public string? FromBestStyle(RankGain gain) => _fromBestScale.StyleOf(gain);

    public string? ExpectedGainStyle(DungeonGain gain) => _dungeonScale.StyleOf(ExpectedGainOf(gain));

    public RankGain? FromBest(RankRow row)
    {
        if (Best == null || row == Lines[0].Result) return null;
        var leader = Lines[0].Result;
        var margin = row == Base ? Margin(leader) : row.BestMargin ?? Math.Sqrt(row.Margin * row.Margin + leader.Margin * leader.Margin);
        return new(Focus.Measure, Percent(Gain(row) - Gain(leader)), Percent(margin));
    }

    public RowStage? StageOf(RankRow row)
    {
        var report = Ranking.Result.Stages.ElementAtOrDefault(row.LastStage - 1);
        if (row.Precision is not { } precision) return report == null ? null : new(row.LastStage, $"{StageTitle} {row.LastStage}", StageText(report, row.LastStage));
        var percent = report?.TargetError is > 0 and var error ? error : RankPrecisions.PercentOf(Focus.PrecisionMeasure, precision);
        return new(RankPrecisions.NumberOf(precision), RankPrecisions.NameOf(precision), $"{RankPrecisions.StageTextOf(precision)}: a margin within ±{percent.ToString("0.##", _culture)}%");
    }

    public IReadOnlyList<RankingDetail> Details
    {
        get
        {
            var settings = Ranking.Settings;
            var details = new List<RankingDetail>();
            if (settings.Dungeon == null)
            {
                details.Add(new("Fight length", $"{settings.DurationSeconds.ToString("0.###", _culture)} s"));
                details.Add(new("Targets", SimProfileReportHead.FightOf(settings)[0]));
            }
            else
            {
                details.Add(new("Dungeon", string.Join(", ", SimProfileReportHead.FightOf(settings))));
                if (Ranking.Result.Results.FirstOrDefault(r => r.CandidateId == null) is { } full) details.Add(new("Mean length", TimeText(full.Result.DurationSeconds)));
            }
            if (Focus.Survival != null) details.Add(new("Focus", Focus.Name));
            if (Best != null) details.Add(new("Margin of the best row", $"± {MarginText(Best.Result)}"));
            var candidates = Ranking.Customizations?.Candidates ?? Ranking.Bag?.Simmed ?? Ranking.Rows.Count + Ranking.LeftOutRows;
            if (candidates > 0) details.Add(new(IsCustomizations ? "Changes simmed" : "Candidates", NumberText(candidates)));
            var fights = Ranking.Result.Stages.Sum(s => s.Fights) + (Ranking.Customizations?.Fights ?? 0);
            if (fights > 0) details.Add(new("Fights of the stages", NumberText(fights)));
            if (Ranking.Details is { } run)
            {
                details.Add(new("Time taken", TimeText(run.Seconds)));
                details.Add(new("Engine version", run.EngineVersion));
            }
            if (settings.Seeds is { } seeds) details.Add(new("Seed", seeds.Run.ToString()));
            return details;
        }
    }

    public string GainText(RankGain gain) => Signed(RankFocus.LowerIsBetter(gain.Measure) ? -gain.Percent : gain.Percent);

    public string MarginText(RankGain gain) => Unsigned(gain.MarginPercent);

    public string ExpectedGainText(DungeonGain gain) => GainText(ExpectedGainOf(gain));

    public string ChanceText(DungeonGain gain) =>
        (gain.Chance is > MostChanceShown and < 1 ? "> " : "") + (gain.Chance < 1 ? Math.Min(gain.Chance, MostChanceShown) : gain.Chance).ToString("0.#%", _culture);

    public string? NotOfferedText(DungeonGain gain) => gain.Offered ? null : $"not at {Ranking.Drops!.Run.Title}";

    public static string VerdictText(int verdict) => verdict switch { > 0 => "Better", < 0 => "Worse", _ => "Too close to call" };

    public string VerdictText(RankRow row) => VerdictText(Verdict(row));

    public string VerdictTip(RankRow row) =>
        $"{MeanText(row.Mean)} {Unit} against {MeanText(Base.Mean)}. Chance alone could move the difference by up to {MeanText(Margin(row))}{(IsBalance ? "" : $" {Unit}")} over {NumberText(row.Fights)} fights.{OtherGainsText(row)}";

    public string GroupText(RankingGroup group)
    {
        if (IsBag && group.Lines.Count == 0) return "no ties";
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

    private bool IsBalance => Focus.Measure == RankMeasure.Balance;

    private RankingLine PickOf(RankingLine first) => IsBag && _preferFewestChanges
        ? RankingGroups.InOrderOfChanges(Lines.Where(l => l == first || l.TiesTheBest && Verdict(l.Result) > 0)).First()
        : first;

    public int PlaceOfCurrentBuildIn(IReadOnlyList<RankingLine> lines) => lines.TakeWhile(l => Gain(l.Result) > 0).Count();

    private static RankGain? LossOf(IReadOnlyList<RankGain> gains) => gains.Where(g => g.Verdict < 0).Select(g => (RankGain?)g).FirstOrDefault();

    private RankGain ExpectedGainOf(DungeonGain gain) => new(Focus.Measure, Percent(gain.ExpectedGain), 0);

    public static string GainTitleOf(RankMeasure measure) => $"{(measure == RankMeasure.Balance ? RankFocus.NameOf(measure) : RankFocus.UnitOf(measure))} {GainWordOf(measure)}";

    private static string GainWordOf(RankMeasure measure) => RankFocus.LowerIsBetter(measure) ? "change" : "gain";

    private RankValue ValueOf(MeasuredMean value, RankMeasure measure) => new(RankFocus.UnitOf(measure), NumberText(value.Mean), NumberText(value.Margin));

    private static string ChangedText(int pieces) => $"{pieces} changed {(pieces == 1 ? "piece" : "pieces")}";

    public string TimeText(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds));
        if (time.TotalHours >= 1) return $"{NumberText(Math.Floor(time.TotalHours))} h {time.Minutes} min";
        return time.TotalMinutes >= 1 ? $"{time.Minutes} min{(time.Seconds > 0 ? $" {time.Seconds} s" : "")}" : $"{seconds.ToString("0.#", _culture)} s";
    }

    private string OtherGainsText(RankRow row) => string.Concat(Focus.OtherMeasures.Select(m => GainOf(row, m) is { } gain
        ? $" {GainTitleOf(m)} {GainText(gain)} ± {MarginText(gain)}."
        : ""));

    private RankGain GainOf(RankRow row, RankRow against) =>
        new(Focus.Measure, PercentOf(RankComparison.Gain(Focus.Measure, row, against), against), PercentOf(RankComparison.Margin(row, against), against));

    private RankGain? GainOf(RankRow row, RankRow against, RankMeasure measure)
    {
        if (measure == Focus.Measure) return GainOf(row, against);
        if (MeanOf(row, measure) is not { GainMargin: { } margin } own || MeanOf(against, measure) is not { } worn) return null;
        var gain = RankFocus.LowerIsBetter(measure) ? worn.Mean - own.Mean : own.Mean - worn.Mean;
        return new(measure, PercentOf(gain, worn.Mean), PercentOf(margin, worn.Mean));
    }

    private static MeasuredMean? MeanOf(RankRow row, RankMeasure measure) => measure == RankMeasure.Dps ? row.Dps : row.Survival;

    public SimProfile ProfileOf(SimcProfile worn, RankingLine? line)
    {
        var profile = line == null ? worn : worn with { Build = line.Row.Change.ApplyTo(worn.Build) };
        return new(profile, Ranking.Settings.WithOverridesOf(profile.Build) with { Seeds = null });
    }

    public IReadOnlyList<AppliedOverride> Overrides => Ranking.Result.Results.FirstOrDefault(r => r.CandidateId == null)?.Result.Overrides ?? [];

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
