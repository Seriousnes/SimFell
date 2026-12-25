namespace FellowshipSim.Core.Import;

public sealed class SimcLineException(string part, int line, string text, string problem, LinePlace? at = null)
    : FormatException($"{part} line {line} '{text}': {problem}.")
{
    public int Line { get; } = line;
    public string Problem { get; } = problem;
    public LinePlace? At { get; } = at;
}
