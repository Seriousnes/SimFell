using System.Text.RegularExpressions;

namespace FellowshipSim.Engine;

public sealed partial record CopyLine(string Name, string? Source)
{
    public const string FormProblem = "a copy is " + SimProfile.Copy + "=<name> or " + SimProfile.Copy + "=<name>,<source>";

    private const string NameGroup = "name", SourceGroup = "source";

    [GeneratedRegex("""^(?:"(?<name>[^"]+)"|(?<name>[^",]+))\s*(?:,\s*(?:"(?<source>[^"]+)"|(?<source>[^"]+)))?$""")]
    private static partial Regex Form();

    public static CopyLine Parse(string value)
    {
        var form = Form().Match(value.Trim());
        var name = form.Groups[NameGroup].Value.Trim();
        var source = form.Groups[SourceGroup];
        if (name.Length == 0) throw new FormatException(FormProblem);
        return new CopyLine(name, source.Success ? source.Value.Trim() : null);
    }

    public string Format() => $"{SimProfile.Copy}=\"{Name}\"{(Source == null ? "" : $",\"{Source}\"")}";
}
