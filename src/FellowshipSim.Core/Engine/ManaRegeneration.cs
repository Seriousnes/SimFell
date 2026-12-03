using FellowshipSim.Core.Domain;

namespace FellowshipSim.Core.Engine;

/// <summary>
/// A hero's passive Mana regeneration: each tick, the hero gains its max Mana times <see cref="Rate"/> in combat (an enemy in
/// combat) and times <see cref="OutOfCombatRate"/> out of combat (the hero record's base attributes <c>ManaRegenRate</c>,
/// <c>ManaRegenTickTime</c>, <c>OutOfCombatManaRegenRate</c> and <c>OutOfCombatManaRegenTickTime</c>), times each of
/// <see cref="Multipliers"/>, and times <see cref="SpiritOfHeroismRateMultiplier"/> while the hero has its Spirit of Heroism.
/// The ticks are <see cref="TickSeconds"/> apart, times <see cref="SpiritOfHeroismTickTimeMultiplier"/> under Spirit of
/// Heroism, each a whole number of server frames.
/// </summary>
public sealed class ManaRegeneration
{
    /// <summary>
    /// Effects 2277 (the healers' Spirit of Heroism, "Mana regeneration is increased by 600%") and 2662: ManaRegenRate
    /// MultiplyCompound 3.
    /// </summary>
    public const double SpiritOfHeroismRateMultiplier = 3.0;

    /// <summary>Effects 2277 and 2662: ManaRegenTickTime MultiplyCompound 0.5.</summary>
    public const double SpiritOfHeroismTickTimeMultiplier = 0.5;

    private readonly Hero _hero;
    private readonly ResourceDef _mana;

    /// <param name="hero">The hero gaining the Mana.</param>
    /// <param name="mana">The hero's Mana resource; its <see cref="ResourceDef.Max"/> is the max Mana.</param>
    /// <param name="rate">The record's <c>ManaRegenRate</c>: a share of max Mana each tick in combat.</param>
    /// <param name="tickSeconds">The record's <c>ManaRegenTickTime</c>.</param>
    /// <param name="outOfCombatRate">The record's <c>OutOfCombatManaRegenRate</c>.</param>
    /// <param name="outOfCombatTickSeconds">The record's <c>OutOfCombatManaRegenTickTime</c>.</param>
    public ManaRegeneration(Hero hero, ResourceDef mana, double rate, double tickSeconds, double outOfCombatRate, double outOfCombatTickSeconds)
    {
        _hero = hero;
        _mana = mana;
        Rate = rate;
        TickSeconds = tickSeconds;
        OutOfCombatRate = outOfCombatRate;
        OutOfCombatTickSeconds = outOfCombatTickSeconds;
    }

    public double Rate { get; }
    public double TickSeconds { get; }
    public double OutOfCombatRate { get; }
    public double OutOfCombatTickSeconds { get; }

    /// <summary>Factors of the Mana every second a hero's own rules add.</summary>
    public List<Func<SimTime, double>> Multipliers { get; } = new();

    /// <summary>
    /// The time from one tick to the next now: the tick time, under Spirit of Heroism times its tick time multiplier, rounded up
    /// to whole server frames (<see cref="PeriodicEffect.ServerFrameSeconds"/>). The regeneration is a one-shot FTimerManager
    /// timer set again in its own callback (hero tick 0x1453096E0, set at 0x145309838 to 0x145309905), with the tick time read
    /// as it is set; a timer fires in the first frame past its expiry and the rest of that frame is dropped (FTimerManager::Tick
    /// 0x144057ED0), at NetServerMaxTickRate=30 (BaseEngine.ini; game-data-binary, build 26320967). Combat logs, the 26 Sylvie
    /// slices of patch 0.5.1.0: out of it her Mana rises 0.72 every 0.1 s (3 frames); under it 2.16 every 2 frames (0.067 s for a tick time of
    /// 0.05 s), about 32.4 a second (kYCNMwGW6cRKngr2 fight 2: 762.45 at 118.376 to 797.01 at 119.412, 16 ticks in 1.036 s;
    /// mThk4v1f8WGbBd7Q fight 1: 72.54 at 117.080 to 156.78 at 119.655, 39 ticks in 2.575 s).
    /// </summary>
    public double TickPeriod(SimTime now)
    {
        double seconds = _hero.Auras.HasAura(_hero.SpiritOfHeroismAura, now) ? TickSeconds * SpiritOfHeroismTickTimeMultiplier : TickSeconds;
        double frames = Math.Ceiling(seconds / PeriodicEffect.ServerFrameSeconds - 1e-9);
        return Math.Max(1.0, frames) * PeriodicEffect.ServerFrameSeconds;
    }

    /// <summary>The Mana of one tick now.</summary>
    public double PerTick(SimulationContext ctx)
    {
        var now = ctx.CurrentTime;
        double perTick = _mana.Max * (ctx.ActiveEnemies.Count > 0 ? Rate : OutOfCombatRate);
        for (int i = 0; i < Multipliers.Count; i++) perTick *= Multipliers[i](now);
        if (_hero.Auras.HasAura(_hero.SpiritOfHeroismAura, now)) perTick *= SpiritOfHeroismRateMultiplier;
        return perTick;
    }

    /// <summary>The Mana every second now.</summary>
    public double PerSecond(SimulationContext ctx) => PerTick(ctx) / TickPeriod(ctx.CurrentTime);

    /// <summary>
    /// Starts the ticks for one fight: the first one <see cref="TickPeriod"/> after the start, each the Mana of one tick at the
    /// rate of its time. One tick time serves in and out of combat, so a record with two different tick times is refused.
    /// </summary>
    public void Start(SimulationContext ctx)
    {
        if (TickSeconds != OutOfCombatTickSeconds)
            throw new InvalidOperationException($"{_hero.Name}'s Mana ticks every {TickSeconds} s in combat and {OutOfCombatTickSeconds} s out of it.");
        void Tick(SimulationContext c)
        {
            _hero.GainResource(_mana, PerTick(c), c);
            c.Schedule(SimTime.FromSeconds(TickPeriod(c.CurrentTime)), Tick, "Mana regeneration");
        }
        ctx.Schedule(SimTime.FromSeconds(TickPeriod(ctx.CurrentTime)), Tick, "Mana regeneration");
    }
}
