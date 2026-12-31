using HelenaHero = FellowshipSim.Core.Heroes.Helena.Helena;

namespace FellowshipSim.Engine.Replay.Heroes.Helena;

internal sealed class ToughnessTierModel
{
    public const double LoggedAmountScale = 100.0;

    public const double ReadingSlack = 3.0;

    public readonly record struct Reading(double Amount, double Maximum);

    private readonly record struct PendingReading(double Timestamp, int? SourceId, bool PlayerSide, Reading Reading);

    private readonly List<PendingReading> _pending = new();
    private double _data = double.NaN;
    private double _maximum;
    private double _synced;

    public void Observe(double timestamp, int? sourceId, bool playerSide, Reading? reading)
    {
        if (_pending.Count > 0 && _pending[0].Timestamp != timestamp) Flush(timestamp, null);
        if (reading is { } value) _pending.Add(new PendingReading(timestamp, sourceId, playerSide, value));
    }

    public double? Hit(double timestamp, int? sourceId, bool writes, double damage, Reading? reading)
    {
        Flush(timestamp, sourceId);
        if (double.IsNaN(_data))
        {
            if (reading is { } first) Start(first);
            return null;
        }
        if (reading is { } scaled) Rescale(scaled.Maximum);
        var loss = writes ? Loss(damage, _data) : 0.0;
        var share = _synced / _maximum;
        if (reading is { } after)
        {
            if (Math.Abs(after.Amount - (_data - loss)) > ReadingSlack + LoggedAmountScale && Math.Abs(after.Amount - _data) > ReadingSlack)
            {
                var before = Nearest(after.Amount, damage, writes);
                share = before / _maximum;
                _synced = before;
            }
            _data = after.Amount;
        }
        else _data -= loss;
        if (writes) _synced = _data;
        return share;
    }

    public double? ShareAt(double timestamp)
    {
        if (_pending.Count > 0 && _pending[0].Timestamp != timestamp) Flush(timestamp, null);
        return double.IsNaN(_data) ? null : _synced / _maximum;
    }

    private void Flush(double timestamp, int? hitSource)
    {
        foreach (var pending in _pending)
        {
            if (pending.Timestamp == timestamp && hitSource != null && (pending.PlayerSide || pending.SourceId == hitSource)) continue;
            Apply(pending.Reading);
        }
        _pending.Clear();
    }

    private void Start(Reading reading)
    {
        _data = reading.Amount;
        _maximum = reading.Maximum;
        _synced = reading.Amount;
    }

    private void Apply(Reading reading)
    {
        if (double.IsNaN(_data))
        {
            Start(reading);
            return;
        }
        Rescale(reading.Maximum);
        if (Math.Abs(reading.Amount - _data) > ReadingSlack) _synced = reading.Amount;
        _data = reading.Amount;
    }

    private void Rescale(double maximum)
    {
        if (maximum <= 0 || _maximum <= 0 || maximum == _maximum) return;
        _data *= maximum / _maximum;
        _maximum = maximum;
    }

    private static double ReductionShare(int tier)
    {
        var reduction = tier == 0 ? 0.0 : HelenaHero.ToughnessTierReductions[tier - 1];
        return reduction / (1.0 - reduction);
    }

    private double Loss(double damage, double data) => LoggedAmountScale * damage * ReductionShare(HelenaHero.ToughnessTier(data / _maximum));

    private double Nearest(double after, double damage, bool writes)
    {
        var best = after;
        var found = false;
        for (var tier = 1; tier <= HelenaHero.ToughnessTierReductions.Length; tier++)
        {
            var candidate = writes ? after + LoggedAmountScale * damage * ReductionShare(tier) : after;
            if (HelenaHero.ToughnessTier(candidate / _maximum) != tier) continue;
            if (found && Math.Abs(candidate - _data) >= Math.Abs(best - _data)) continue;
            best = candidate;
            found = true;
        }
        return best;
    }
}
