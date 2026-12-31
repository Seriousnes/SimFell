namespace FellowshipSim.Core.Heroes.Sylvie;

public sealed class SylvieGarden
{
    private readonly record struct Boomshroom(SimTime Mature, SimTime Ends);

    private readonly List<PricklyVineSpawn> _vines = new();
    private readonly List<Boomshroom> _shrooms = new();

    public void AddVine(PricklyVineSpawn vine) => _vines.Add(vine);

    public int Vines(SimTime now)
    {
        _vines.RemoveAll(v => v.Ends <= now);
        return _vines.Count;
    }

    public int UncommandedVines(SimTime now)
    {
        Vines(now);
        var count = 0;
        foreach (var vine in _vines) if (Commandable(vine, now)) count++;
        return count;
    }

    public PricklyVineSpawn? FirstUncommandedVine(SimTime now)
    {
        Vines(now);
        PricklyVineSpawn? first = null;
        foreach (var vine in _vines)
            if (Commandable(vine, now) && (first == null || vine.WitherStarts < first.WitherStarts)) first = vine;
        return first;
    }

    private static bool Commandable(PricklyVineSpawn vine, SimTime now) => !vine.Commanded && vine.WitherStarts > now;

    public void AddBoomshrooms(SimTime now, int count, double growSeconds, double lifeSeconds)
    {
        for (var i = 0; i < count; i++) _shrooms.Add(new(now + SimTime.FromSeconds(growSeconds), now + SimTime.FromSeconds(lifeSeconds)));
    }

    public int MatureBoomshrooms(SimTime now)
    {
        _shrooms.RemoveAll(s => s.Ends <= now);
        var count = 0;
        foreach (var boomshroom in _shrooms) if (boomshroom.Mature <= now) count++;
        return count;
    }

    public int TakeMatureBoomshrooms(SimTime now, int most)
    {
        var count = Math.Min(MatureBoomshrooms(now), most);
        for (var taken = 0; taken < count; taken++) _shrooms.RemoveAt(FirstMature());
        return count;
    }

    private int FirstMature()
    {
        var first = 0;
        for (var i = 1; i < _shrooms.Count; i++) if (_shrooms[i].Mature < _shrooms[first].Mature) first = i;
        return first;
    }

    public void Reset()
    {
        _vines.Clear();
        _shrooms.Clear();
    }
}
