using FellowshipSim.Core.APL;
using FellowshipSim.Core.APL.Editing;
using FellowshipSim.Engine.Services;

namespace FellowshipSim.Engine.Simc;

/// <summary>
/// The check and completion list of a .simc file: the engine's check of its action list (<see cref="AplListCheck"/>) and its
/// profile (<see cref="SimProfile.Problems"/>), the tokens of both, <see cref="ListEdits"/> on its action lines and
/// <see cref="SimcProfileEdits"/> on its profile lines.
/// </summary>
public sealed class SimcLanguage
{
    private readonly Vocabularies _vocabularies = new();

    /// <summary>The check of the file. A file with no hero the engine has has no action list check.</summary>
    public SimcCheck? Check(string? path, string text) => Safely(() =>
    {
        var file = SimcFile.Of(path, text);
        var actionList = file.Hero is { } hero ? _vocabularies.For(hero).CheckList(file.ActionList) : null;
        var tokens = SimcProfileTokens.Of(file, text, comments: actionList == null);
        if (actionList != null) tokens.AddRange(actionList.Tokens);
        return new SimcCheck(tokens, actionList, SimProfile.Problems(file.Profile));
    });

    /// <summary>The completion list at <paramref name="offset"/>. <paramref name="always"/> is true for a list the user asked for.</summary>
    public CompletionList? Complete(string? path, string text, int offset, bool always) => Safely(() =>
    {
        var file = SimcFile.Of(path, text);
        bool onProfileLine = file.ProfileLines.Contains(text.AsSpan(0, Math.Clamp(offset, 0, text.Length)).Count('\n'));
        var actions = file.Hero is { } hero && !onProfileLine ? ListEdits.Open(_vocabularies.For(hero), file.ActionList, offset, always) : null;
        return SimcProfileEdits.Open(file, text, offset, always, actions);
    });

    /// <summary>
    /// The check of a text of setting lines alone, each line's key one of <paramref name="keys"/>: the lines' tokens and
    /// comments, and their problems, with a problem for each line of another key.
    /// </summary>
    public static SimcCheck? CheckLines(string text, IReadOnlyCollection<string> keys) => Safely(() =>
    {
        var file = SimcFile.Of(null, text);
        var problems = SimProfile.Problems(text).ToList();
        string[] lines = text.Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            if (!file.ProfileLines.Contains(n)) continue;
            string key = SimProfile.KeyOf(lines[n].Trim());
            if (!keys.Contains(key) && problems.All(p => p.Line != n + 1)) problems.Add(new SimProfileProblem(n + 1, $"{key} is not a line of this card: its lines are {string.Join(", ", keys)}"));
        }
        return new SimcCheck(SimcProfileTokens.Of(file, text, comments: true), null, [.. problems.OrderBy(p => p.Line ?? 0)]);
    });

    /// <summary>The completion list at <paramref name="offset"/> of a text of setting lines alone, each line's key one of <paramref name="keys"/>.</summary>
    public static CompletionList? CompleteLines(string text, int offset, bool always, IReadOnlyCollection<string> keys) => Safely(() =>
        SimcProfileEdits.Open(SimcFile.Of(null, text), text, offset, always, null, keys));

    // A check that throws is no check, as in the app (ExpressionChecks): the file keeps no colours and no problems.
    private static T? Safely<T>(Func<T?> work) where T : class
    {
        try
        {
            return work();
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return null;
        }
    }
}
