namespace FellowshipSim.Engine.Replay;

internal interface IHeroHitPart
{
    double DamageTakenFactor { get; }

    double? ResourceShare(LogHitTaken hit, ResourceDef resource);

    void BeforeHit(LogHitTaken hit, in IncomingHit incoming, double loggedRemaining);
}
