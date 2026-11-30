namespace FellowshipSim.Core.Engine;

/// <summary>
/// The hero's values at each second of a sim's fights, the mean over the fights going at that second (fights with a hit
/// taken, heal or absorb): <see cref="Healing"/> is its heals and the damage its absorbs took, <see cref="Taken"/> its damage
/// taken, <see cref="Mitigated"/> the damage armor, avoidance and blocks took from it, and <see cref="SelfHealing"/> its
/// heals on itself and the damage its absorbs on itself took.
/// </summary>
public sealed record HeroSeries(IReadOnlyList<double> Healing, IReadOnlyList<double> Taken, IReadOnlyList<double> Mitigated, IReadOnlyList<double> SelfHealing);
