namespace FellowshipSim.Engine.Replay;

internal sealed class MemberLevels(int actorId, string hero, bool simulated)
{
    public const int ClassCount = 3;

    public int ActorId { get; } = actorId;
    public string Hero { get; } = hero;

    public bool Simulated { get; } = simulated;

    public double BeforeAbsorbs { get; set; }

    public double OwnHeals { get; set; }
    public double OwnAbsorbs { get; set; }

    public double PartyHeals { get; set; }
    public double PartyAbsorbs { get; set; }

    public double OtherHeals => (Simulated ? 0 : OwnHeals) + PartyHeals;
    public double OtherAbsorbs => (Simulated ? 0 : OwnAbsorbs) + PartyAbsorbs;

    public double Answered => BeforeAbsorbs - OtherHeals - OtherAbsorbs;

    public double[] UnmitigatedOutside { get; } = new double[ClassCount];
    public double[] BeforeAbsorbsOutside { get; } = new double[ClassCount];

    public int[] LandedOutside { get; } = new int[ClassCount];
    public int HitCount { get; set; }
}
