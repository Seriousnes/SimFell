namespace FellowshipSim.Tests;

internal static class LogDisagreements
{
    public const int MostListed = 200;

    public static string Message<T>(string claim, int compared, IReadOnlyList<T> disagreements)
    {
        var listed = string.Join(Environment.NewLine, disagreements.Take(MostListed));
        var rest = disagreements.Count > MostListed ? $"{Environment.NewLine}and {disagreements.Count - MostListed} more" : "";
        return $"{claim}: {disagreements.Count} of {compared} disagree with the log:{Environment.NewLine}{listed}{rest}";
    }
}
