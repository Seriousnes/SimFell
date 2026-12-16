using FellowshipSim.Logs;

namespace FellowshipSim.Tests;

internal static class LogTestFights
{
    public static IReadOnlyList<DownloadedFight> Helena { get; } =
    [
        new("byNz9dfL2THQJmqG", 14, 2),
        new("CTxb1K6ZHQMpXhAV", 33, 65),
        new("CTxb1K6ZHQMpXhAV", 35, 65),
        new("JQ31WV9rwXykTxRh", 8, 2),
        new("jwLJdt3kXK2qPRcx", 1, 4),
        new("Nxz1Wynf7wFgDZYb", 40, 136),
        new("Nxz1Wynf7wFgDZYb", 45, 136),
        new("p97ZFWxhXqV24twC", 4, 3),
        new("p97ZFWxhXqV24twC", 5, 3),
        new("pPCq7aHWXzgQtw4r", 6, 4),
        new("rDRtgqawPMzAQ1BW", 22, 1),
        new("tXRH14pmTMJLcbdg", 36, 2),
        new("tYaFAZ2vhJL9HWCc", 7, 2),
        new("vQLCZpFyKATw1nb2", 10, 3),
        new("wVdgQmkMJq49X8Dp", 87, 205),
    ];

    public static IReadOnlyList<DownloadedFight> Meiko { get; } =
    [
        new("2Fbw4JtZLcQzGyAP", 13, 104),
        new("2tFmjpRHqVLYQxy9", 3, 19),
        new("6MzG2Ffjq1Hb7ZcL", 6, 4),
        new("6MzG2Ffjq1Hb7ZcL", 7, 4),
        new("8N9xTJktWgZXKmwq", 1, 1),
        new("BDpJTdPRAw49b6mz", 1, 4),
        new("Cw8HD24kKX9v1GJd", 16, 130),
        new("dQH1AJv4PcWDwZtB", 4, 2),
        new("dTv63fPMLYhm4n8J", 8, 86),
        new("fcVP7CbmjNDaLKd3", 11, 75),
        new("fcVP7CbmjNDaLKd3", 12, 87),
        new("gaLC2c3qKvhAxBtp", 1, 3),
        new("GFyKjHMPfd3khmL2", 2, 3),
        new("HMmdAvYRP4fTXnk8", 18, 107),
        new("hxZfy4mp81XrqGQY", 1, 3),
        new("KXvaNWGpZqRVwQ6g", 13, 2),
        new("KXvaNWGpZqRVwQ6g", 14, 2),
        new("KXvaNWGpZqRVwQ6g", 15, 2),
        new("PCyzqnLDHxkdfwFB", 14, 51),
        new("PCyzqnLDHxkdfwFB", 15, 51),
        new("pfGADFc7ybBPdKz3", 2, 23),
        new("pQXJCLTNDdKRGwPy", 12, 3),
        new("Qg8Tc7whZCKmLatj", 8, 54),
        new("r4MQ9G1FvAjBJnTc", 7, 59),
        new("t6YbMNdGx3FzpcgH", 2, 19),
        new("t6YbMNdGx3FzpcgH", 6, 50),
        new("VTm4J8HgBbfxXCvw", 5, 57),
        new("vWrBDCMPXmdGykft", 5, 55),
        new("yzdbZxVCGqJk3fQc", 7, 3),
        new("Z1KpFzgALDNTjrGx", 15, 2),
        new("Z1KpFzgALDNTjrGx", 7, 2),
        new("ZX3zLJKp4fYc6yHF", 27, 2),
    ];

    public static IReadOnlyList<DownloadedFight> Xavian { get; } =
    [
        new("3q9Za4BWJmVLgHy1", 9, 1),
        new("gpTJ8RD14XyaQ2Hk", 21, 1),
        new("NhHDGB34KbyrxZzm", 12, 94),
        new("ZyYj3NDb4pa7GhwQ", 4, 2),
        new("ZyYj3NDb4pa7GhwQ", 7, 2),
    ];

    public static IReadOnlyList<DownloadedFight> Of(string heroName) => heroName switch
    {
        nameof(Helena) => Downloaded(Helena),
        nameof(Meiko) => Downloaded(Meiko),
        nameof(Xavian) => Downloaded(Xavian),
        _ => throw new ArgumentException($"no log test fights of {heroName}", nameof(heroName)),
    };

    private static IReadOnlyList<DownloadedFight> Downloaded(IReadOnlyList<DownloadedFight> fights)
    {
        var library = new ReplayLibrary(Path.Combine(TestPaths.RepositoryRoot, "data"));
        if (library.ListDownloadedFights().Count == 0) return [];
        var missing = fights.Where(f => !library.HasRawFight(f.ReportCode, f.FightId, f.PlayerId)).Select(f => $"{f.ReportCode}_fight{f.FightId}_p{f.PlayerId}").ToList();
        Assert.True(missing.Count == 0, $"data/fights lacks {missing.Count} listed fights: {string.Join(", ", missing)}");
        return fights;
    }
}
