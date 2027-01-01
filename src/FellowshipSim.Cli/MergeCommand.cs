using System.CommandLine;

namespace FellowshipSim.Cli;

public sealed class MergeCommand : Command
{
    private const string FileHelpName = "file";

    public static IReadOnlyList<string> Formats { get; } = [SimfellCommand.NameOf(CliOutputFormat.Json), SimfellCommand.NameOf(CliOutputFormat.Html)];

    public Argument<string[]> Files { get; } = new("files")
    {
        Description = $"Files of --format {SimfellCommand.NameOf(CliOutputFormat.Results)}, all of one patch and one engine version. The report has their profiles in the order of the files.",
        Arity = ArgumentArity.OneOrMore,
    };

    public Option<string> Format { get; } = new("--format")
    {
        Description = $"Report format. {SimfellCommand.NameOf(CliOutputFormat.Json)} is the SimProfileReport record. {SimfellCommand.NameOf(CliOutputFormat.Html)} is a page with a row for each profile and a bar chart for each stat.",
        HelpName = string.Join('|', Formats),
        DefaultValueFactory = _ => SimfellCommand.NameOf(CliOutputFormat.Json),
    };

    public Option<string?> Output { get; } = new("--output")
    {
        Description = "Writes the report to this file, in a folder created when it does not exist (default: stdout).",
        HelpName = FileHelpName,
    };

    public MergeCommand() : base("merge", "Merges the results of sims run apart into one report.")
    {
        Format.AcceptOnlyFromAmong([.. Formats]);
        Arguments.Add(Files);
        Options.Add(Format);
        Options.Add(Output);
    }
}
