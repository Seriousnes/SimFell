using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Engine;
using FellowshipSim.Core.Heroes.Aeona;
using FellowshipSim.Core.Import;
using FellowshipSim.Tests.Functional;

namespace FellowshipSim.Tests;

public sealed class AeonaTalentFight
{
    public SimulationContext Ctx { get; }

    public Aeona Hero { get; }

    public EnemyTarget Enemy { get; }

    public ForcedProcs Procs { get; }

    public Dictionary<ProcKey, bool> Forced { get; } = new();

    public SimTime Now => Ctx.CurrentTime;

    public double Intellect => Hero.PrimaryAttribute(Now);

    public AeonaTalentFight(int[]? talents = null, int[]? legendaries = null)
    {
        Hero = (Aeona)HeroImporter.Import(new CharacterBuild
        {
            Hero = "Aeona", PrimaryStat = 200, Stamina = 500, Talents = [.. talents ?? []], LegendaryItemIds = [.. legendaries ?? []],
        });
        Ctx = new SimulationContext(Hero) { Deaths = true };
        Ctx.MakeParty([
            new PartyMemberSpec("Tanky", Role.Tank, "Xavian", 600, 700),
            new PartyMemberSpec("Frosty", Role.Dps, "Rime", 500, 300),
            new PartyMemberSpec("Sparky", Role.Dps, "Ardeos", 500, 300)]);
        Procs = new ForcedProcs(new ScriptedHeals(new NoDamageSpread(Ctx.Outcomes)) { Outcome = new HealOutcome(false, 1.0) },
            key => Forced.TryGetValue(key, out var forced) ? forced : null);
        Ctx.Outcomes = Procs;
        Enemy = AddEnemy(1);
        Hero.CurrentTarget = Enemy;
        Hero.ResetForIteration();
        Hero.BeginFight(Ctx);
    }

    public EnemyTarget AddEnemy(int id) => Ctx.AddEnemy(id, 1, $"Enemy {id}", maxHealth: 100_000_000);

    public void RunTo(double seconds)
    {
        Ctx.Schedule(SimTime.FromSeconds(seconds) - Ctx.CurrentTime, _ => { }, "Test");
        Ctx.RunUntil(SimTime.FromSeconds(seconds));
    }

    public void Change(StatType stat, double amount) =>
        Hero.Auras.Apply(AuraDef.Internal($"Test {stat}", 0, modifiers: StatModifier.Add(stat, amount)), Now);

    public void Stagger(PartyMember member, double amount) => Hero.DeferredFate.Add(Ctx, member, amount);

    public void FillHealth()
    {
        foreach (var member in Ctx.Party) member.Health.Set(member.Health.Max, Ctx);
    }

    public List<double> PlainHits(int logId, EnemyTarget? on = null)
    {
        var hits = new List<double>();
        Hero.OnDamageDealt += (in DamageContext hit) =>
        {
            if (hit.AbilityId == logId && (on == null || hit.Target == on)) hits.Add(hit.IsCrit ? hit.Amount / 2 : hit.Amount);
        };
        return hits;
    }
}
