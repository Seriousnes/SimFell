namespace FellowshipSim.UI.Services;

public sealed class SavedReportException(string message, bool canRetry = false) : Exception(message)
{
    public bool CanRetry { get; } = canRetry;
}
