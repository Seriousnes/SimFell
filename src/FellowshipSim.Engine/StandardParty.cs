using FellowshipSim.Core.Domain;
using FellowshipSim.Core.Import;

namespace FellowshipSim.Engine;

public static class StandardParty
{
    public const string Tank = "Helena";

    public const string Healer = "Vigour";

    public const string FirstDps = "Elarion";

    public const string SecondDps = "Mara";

    public const int Members = PartyComposition.Size - 1;

    public static string HeroOf(Role role) => role switch
    {
        Role.Tank => Tank,
        Role.Healer => Healer,
        _ => FirstDps,
    };

    public static PartyComposition OthersOf(Role heroRole) => PartyComposition.Default with
    {
        Tanks = PartyComposition.Default.Tanks - (heroRole == Role.Tank ? 1 : 0),
        Healers = PartyComposition.Default.Healers - (heroRole == Role.Healer ? 1 : 0),
        Dps = PartyComposition.Default.Dps - (heroRole == Role.Dps ? 1 : 0),
    };

    public static IReadOnlyList<PartyMemberLine> For(Role heroRole, string hero) => For(OthersOf(heroRole), hero);

    public static IReadOnlyList<PartyMemberLine> For(PartyComposition others, string hero)
    {
        var members = new List<PartyMemberLine>();
        foreach (var role in (Role[])[Role.Tank, Role.Healer, Role.Dps])
        {
            var heroes = HeroesOf(role, hero);
            for (var i = 0; i < others.CountOf(role); i++)
            {
                var record = heroes[i % heroes.Count];
                var round = i / heroes.Count;
                members.Add(new PartyMemberLine(round == 0 ? record.Name : $"{record.Name} {round + 1}", role, record.Name));
            }
        }
        return members;
    }

    private static List<GameHeroRecord> HeroesOf(Role role, string hero)
    {
        GameHeroRecord[] standard = role switch
        {
            Role.Tank => [GameHeroData.ByName(Tank)!],
            Role.Healer => [GameHeroData.ByName(Healer)!],
            _ => [GameHeroData.ByName(FirstDps)!, GameHeroData.ByName(SecondDps)!],
        };
        var heroes = standard.Concat(GameHeroData.Heroes.Where(h => h.Role == role))
            .Distinct()
            .Where(h => !h.Name.Equals(hero, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return heroes.Count > 0 ? heroes : [.. standard];
    }
}
