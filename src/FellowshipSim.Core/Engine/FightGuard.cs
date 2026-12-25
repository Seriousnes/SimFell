using System.Runtime.CompilerServices;

namespace FellowshipSim.Core.Engine;

public sealed class FightGuard
{
    public const int MostEventsAtOnce = 100_000;

    private SimTime _time;
    private int _events;

    internal FightGuard(Hero hero)
    {
        hero.OnResourceGained += (_, _, _, ctx) => Count(ctx.CurrentTime);
        hero.OnResourceOverflow += (_, _, now) => Count(now);
        hero.OnResourceSpent += (_, _, now) => Count(now);
        hero.OnCastResolving += _ => Count(_time);
        hero.OnHealthChanged += (_, ctx) => Count(ctx.CurrentTime);
        hero.Auras.OnGained += (_, _, now) => Count(now);
        hero.Auras.OnRemoved += (_, now) => Count(now);
    }

    internal void BeginFight()
    {
        _time = SimTime.Zero;
        _events = 0;
    }

    internal void Count(SimTime now)
    {
        if (now != _time)
        {
            _time = now;
            _events = 0;
        }
        if (++_events > MostEventsAtOnce || !RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new BrokenFightException(BrokenFightException.NoEnd);
    }

    internal static void CheckDamage(double damage)
    {
        if (!double.IsFinite(damage)) throw new BrokenFightException(BrokenFightException.NoDps);
    }
}
