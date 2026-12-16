namespace FellowshipSim.Core.Domain;

public interface IDefensiveEffect
{
    bool DefensiveUp(SimTime now);

    double DamageUnder(double damage, SimulationContext ctx);
}
