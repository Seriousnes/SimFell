namespace FellowshipSim.Core.Heroes.Meiko.Abilities;

internal readonly record struct QuakeRun(PeriodicEffect Ticks, double FirstTickSeconds, SimTime End)
{
    public SimTime NextTick => Ticks.Start + SimTime.FromSeconds(FirstTickSeconds + Ticks.TicksFired * Ticks.Period);
}
