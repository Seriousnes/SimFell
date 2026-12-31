namespace FellowshipSim.Engine.Replay;

internal interface IHeroHitPart
{
    double DamageTakenFactor => 1.0;

    double? ResourceShare(LogHitTaken hit, ResourceDef resource) => null;

    void BeforeHit(LogHitTaken hit, in IncomingHit incoming, double loggedRemaining) { }

    bool HealthPaused(double time) => false;
}
