using System.Text.Json;
using FellowshipSim.Engine.Replay;
using FellowshipSim.Logs;

namespace FellowshipSim.Tests;

internal static class DefaultPatternFights
{
    public static IReadOnlyList<string> Fights { get; } =
    [
        "3q9Za4BWJmVLgHy1_fight9",
        "4vxPMDTk1frNA9LW_fight2",
        "6MzG2Ffjq1Hb7ZcL_fight6",
        "6MzG2Ffjq1Hb7ZcL_fight7",
        "7x26DLN9GzgMqZwT_fight3",
        "7YphBQkMd3KW4FxA_fight15",
        "8N9xTJktWgZXKmwq_fight1",
        "arTJYBCpFcg8nyPW_fight4",
        "CTxb1K6ZHQMpXhAV_fight33",
        "D2ryWcjXNG3QCf8k_fight11",
        "dQH1AJv4PcWDwZtB_fight4",
        "gpTJ8RD14XyaQ2Hk_fight21",
        "HMmdAvYRP4fTXnk8_fight18",
        "JQ31WV9rwXykTxRh_fight8",
        "JwTgytkjcd3YmxWH_fight19",
        "JwTgytkjcd3YmxWH_fight25",
        "KwqQ1WhLcH4FPAZ6_fight16",
        "KwqQ1WhLcH4FPAZ6_fight22",
        "KXvaNWGpZqRVwQ6g_fight13",
        "KXvaNWGpZqRVwQ6g_fight14",
        "NhHDGB34KbyrxZzm_fight12",
        "Nxz1Wynf7wFgDZYb_fight40",
        "PCyzqnLDHxkdfwFB_fight14",
        "PCyzqnLDHxkdfwFB_fight15",
        "pPCq7aHWXzgQtw4r_fight6",
        "Qg8Tc7whZCKmLatj_fight15",
        "rDRtgqawPMzAQ1BW_fight22",
        "tXRH14pmTMJLcbdg_fight36",
        "Vab4Ay9KRgfHTkXw_fight7",
        "wFLN9zGBX7mkCRbJ_fight11",
        "wVdgQmkMJq49X8Dp_fight132",
        "Z1KpFzgALDNTjrGx_fight7",
        "Z1KpFzgALDNTjrGx_fight15",
        "zyVWqf3r9h2PXFZw_fight15",
        "ZyYj3NDb4pa7GhwQ_fight4",
        "ZyYj3NDb4pa7GhwQ_fight7",
    ];

    public static List<DefaultListFitTests.PatchFile> Files() => Of(Fights);

    public static List<DefaultListFitTests.PatchFile> Of(IReadOnlyList<string> fights)
    {
        if (WholeFightFiles.All().Count == 0) return [];
        var paths = fights.Select(f => Path.Combine(WholeFightFiles.FightsDirectory, $"{f}.raw.json")).ToList();
        var missing = paths.Where(p => !File.Exists(p)).Select(Path.GetFileName).ToList();
        Assert.True(missing.Count == 0, $"data/fights lacks {missing.Count} listed fights: {string.Join(", ", missing)}");
        var files = new List<DefaultListFitTests.PatchFile>();
        foreach (var path in paths)
        {
            var raw = File.ReadAllBytes(path);
            using var summary = WholeFight.ToDungeonFight(raw);
            Assert.True(OfThePatch(summary), $"{Path.GetFileName(path)} is no whole fight of {GamePatch.Current.Name} with a difficulty");
            files.Add(new DefaultListFitTests.PatchFile(path, raw));
        }
        return files;
    }

    private static bool OfThePatch(JsonDocument summary)
    {
        var start = DateTimeOffset.FromUnixTimeMilliseconds((long)summary.RootElement.GetProperty("report_start_time").GetDouble()).UtcDateTime;
        return GamePatch.Current.Covers(start, null) && WholeFightFiles.DifficultyOf(summary) != null;
    }
}
