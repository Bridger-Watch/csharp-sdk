namespace BridgerBallistics.Model;

/// <summary>
/// The <c>range_settings</c> block. Values are whole units in the profile's range
/// unit. Maps to <c>start_length</c>, <c>end_length</c>, <c>interval_length</c>,
/// <c>interval_count</c>, <c>zero_range_length</c>, <c>table_display_range_length</c>
/// — the <c>_length</c> suffix is the single-weapon canonical shape Bridger reads.
/// </summary>
public sealed record RangeSettings(
    int Start,
    int End,
    int Interval,
    int IntervalCount,
    int ZeroRange,
    int TableDisplayRange)
{
    /// <summary>
    /// Derives <see cref="IntervalCount"/> from a row count and defaults
    /// <see cref="ZeroRange"/> / <see cref="TableDisplayRange"/> to <paramref name="start"/>.
    /// </summary>
    public static RangeSettings FromRowCount(
        int start, int end, int interval, int rowCount,
        int? zeroRange = null, int? tableDisplayRange = null) =>
        new(start, end, interval, rowCount, zeroRange ?? start, tableDisplayRange ?? start);
}
