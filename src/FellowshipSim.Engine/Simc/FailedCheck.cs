namespace FellowshipSim.Engine.Simc;

public static class FailedCheck
{
    public static string Problem(Exception exception) => $"The check failed with {exception.GetType().Name}: {exception.Message.TrimEnd('.')}";
}
