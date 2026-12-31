namespace FellowshipSim.Core.Domain;

[Flags]
public enum TickHaste
{
    None = 0,
    Rate = 1 << 0,
    Delay = 1 << 1,
}
