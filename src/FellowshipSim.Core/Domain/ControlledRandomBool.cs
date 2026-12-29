namespace FellowshipSim.Core.Domain;

public sealed class ControlledRandomBool
{
    public const int AlwaysIndex = 100;

    public const int HighestIndex = 99;

    public const double NoRollChance = 1e-8;

    private const float NearestPercentOffset = 0.5f;

    private static readonly float[] MissFactors =
    [
        1f, 0.9998428f, 0.9993722f, 0.99858737f, 0.99749f, 0.9960795f, 0.99435335f, 0.9923203f, 0.9899768f, 0.98732316f,
        0.9843581f, 0.98108995f, 0.9775103f, 0.9736325f, 0.9694471f, 0.9649663f, 0.9601838f, 0.9551357f, 0.949759f, 0.94411546f,
        0.9381754f, 0.93194413f, 0.9254396f, 0.918647f, 0.9115809f, 0.9042456f, 0.89664394f, 0.8887729f, 0.8806383f, 0.8722643f,
        0.86363286f, 0.85471284f, 0.8455942f, 0.83619034f, 0.826578f, 0.81675345f, 0.80665857f, 0.7964025f, 0.78590506f, 0.7751902f,
        0.7642751f, 0.75320077f, 0.7418624f, 0.73039883f, 0.7187123f, 0.7068942f, 0.6948568f, 0.68264246f, 0.67032754f, 0.65784895f,
        0.64523506f, 0.6324597f, 0.61956316f, 0.6065269f, 0.59342664f, 0.5801699f, 0.5668392f, 0.55329233f, 0.53985375f, 0.5262087f,
        0.51253676f, 0.49881393f, 0.48504505f, 0.47118133f, 0.45730224f, 0.44341394f, 0.42950326f, 0.41550648f, 0.401567f, 0.38765198f,
        0.37369522f, 0.35974512f, 0.34586886f, 0.3319811f, 0.318152f, 0.3043657f, 0.29064456f, 0.27702478f, 0.2634628f, 0.24998602f,
        0.2365428f, 0.22338282f, 0.2101308f, 0.19711576f, 0.18417555f, 0.17142664f, 0.15881084f, 0.14629236f, 0.133954f, 0.12176839f,
        0.10975429f, 0.09793996f, 0.08632097f, 0.07482787f, 0.063578084f, 0.052495673f, 0.041589346f, 0.030876072f, 0.020395366f, 0.010095097f,
        -1f,
    ];

    private float _missChance = 1f;
    private double _chance = double.NaN;
    private int _index;

    public void Reset()
    {
        _missChance = 1f;
        _chance = double.NaN;
        _index = 0;
    }

    public bool Roll(SimulationContext ctx, ProcKey procKey, double chance, EnemyTarget? target = null)
    {
        if (chance <= NoRollChance) return false;
        if (chance != _chance)
        {
            var isNew = double.IsNaN(_chance);
            _index = chance >= 1.0 && isNew ? AlwaysIndex : Math.Clamp((int)((float)Percentage.PerFraction * (float)chance + NearestPercentOffset), 1, HighestIndex);
            _chance = chance;
        }
        _missChance *= MissFactors[_index];
        var procced = ctx.Outcomes.RollProc(procKey, Math.Min(1.0, 1.0 - _missChance), ctx, target);
        if (procced || _index == AlwaysIndex) _missChance = 1f;
        return procced;
    }
}
