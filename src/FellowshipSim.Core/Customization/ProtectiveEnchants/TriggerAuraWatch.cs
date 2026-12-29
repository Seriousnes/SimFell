namespace FellowshipSim.Core.Customization.ProtectiveEnchants;

internal sealed class TriggerAuraWatch
{
    private readonly Hero _hero;
    private readonly AuraDef _buff;
    private readonly HashSet<AuraId> _triggerAuras;
    private readonly List<AuraContainer> _members = [];

    private TriggerAuraWatch(Hero hero, AuraDef buff, HashSet<AuraId> triggerAuras)
    {
        _hero = hero;
        _buff = buff;
        _triggerAuras = triggerAuras;
    }

    public static bool BindToAbility(Hero hero, int abilityId, AuraDef buff)
    {
        if (hero.Abilities.FirstOrDefault(a => a.Id == abilityId) is not { } trigger) return false;
        var triggerAuras = AuraDef.DeclaredOn([trigger.GetType()]).Where(a => a.LogId > 0).Select(a => a.Id).ToHashSet();
        if (triggerAuras.Count == 0) return false;
        var watch = Watch(hero, buff, triggerAuras);
        hero.OnCastCompleted += (ability, _, now) =>
        {
            if (ability.Id == abilityId && hero.SimContext is { } ctx) watch.FollowParty(ctx, now);
        };
        return true;
    }

    public static bool BindToEffect(Hero hero, int effectId, AuraDef buff)
    {
        var logId = LogIds.Effect(effectId);
        var triggerAuras = AuraDef.DeclaredOn(hero.Abilities.Select(a => a.GetType())).Where(a => a.LogId == logId).Select(a => a.Id).ToHashSet();
        if (triggerAuras.Count == 0) return false;
        Watch(hero, buff, triggerAuras);
        return true;
    }

    private static TriggerAuraWatch Watch(Hero hero, AuraDef buff, HashSet<AuraId> triggerAuras)
    {
        var watch = new TriggerAuraWatch(hero, buff, triggerAuras);
        hero.Auras.OnGained += watch.Gained;
        hero.Auras.OnRemoved += watch.Removed;
        return watch;
    }

    private void FollowParty(SimulationContext ctx, SimTime now)
    {
        var members = ctx.Party.Where(m => !m.IsHero).Select(m => m.Actor.Auras).ToList();
        if (!members.SequenceEqual(_members, ReferenceEqualityComparer.Instance))
        {
            foreach (var container in _members)
            {
                container.OnGained -= Gained;
                container.OnRemoved -= Removed;
            }
            _members.Clear();
            foreach (var container in members)
            {
                container.OnGained += Gained;
                container.OnRemoved += Removed;
                _members.Add(container);
            }
        }
        if (Active(now)) _hero.Auras.Apply(_buff, now);
    }

    private bool Active(SimTime now) =>
        _triggerAuras.Any(id => _hero.Auras.HasAura(id, now) || _members.Any(c => c.HasAura(id, now)));

    private void Gained(Aura aura, int stacksBefore, SimTime now)
    {
        if (_triggerAuras.Contains(aura.Id)) _hero.Auras.Apply(_buff, now);
    }

    private void Removed(Aura aura, SimTime now)
    {
        if (_triggerAuras.Contains(aura.Id) && !Active(now)) _hero.Auras.Remove(_buff, now);
    }
}
