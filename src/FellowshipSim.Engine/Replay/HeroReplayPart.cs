namespace FellowshipSim.Engine.Replay;

internal sealed record HeroReplayPart(string HeroName, Func<int, int, IHeroScriptPart>? ScriptPart, Func<ReplayScript, SimulationContext, IHeroHitPart> HitPart);
