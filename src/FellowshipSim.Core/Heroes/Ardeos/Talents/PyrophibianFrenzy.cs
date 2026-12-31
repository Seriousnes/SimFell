using FellowshipSim.Core.Heroes.Ardeos.Abilities;

namespace FellowshipSim.Core.Heroes.Ardeos.Talents;

public partial class PyrophibianFrenzy : Talent
{
    public static readonly ProcKey ProcKey = ProcKey.Of("pyrophibian_frenzy");
    public const double FirstAttackSeconds = 1.25;

    private readonly ControlledRandomBool _critRolls = new();
    private readonly ControlledRandomBool _otherRolls = new();

    public override string Name => TalentName;
    public override int Id => TalentId;

    public override void Bind(Hero hero)
    {
        var ardeos = (Ardeos)hero;
        var frogs = ardeos.GetAbility<FireFrogs>();
        if (frogs == null) return;
        hero.FightBegun += _ =>
        {
            _critRolls.Reset();
            _otherRolls.Reset();
        };
        ardeos.ForEveryDot(dot =>
        {
            dot.Hit += (in DamageContext hit) =>
            {
                if (hit.SimContext is not { } ctx || hit.Amount <= 0) return;
                var spawns = hit.IsCrit ? _critRolls.Roll(ctx, ProcKey, Tuned.ProcChanceOnCrit) : _otherRolls.Roll(ctx, ProcKey, Tuned.ProcChanceNotCrit);
                if (spawns) frogs.Spawn(ctx, Tuned.NumFrogs, Tuned.FirstAttackSeconds);
            };
        });
    }
}
