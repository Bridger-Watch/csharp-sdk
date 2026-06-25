namespace BridgerBallistics.Model;

/// <summary>
/// A single row of the <c>ballistic_table</c>. On the wire each row looks like:
/// <c>{ "range_yards": 105, "Comeup_distance": -46.0, "comeup_angle": -8.88 }</c>.
/// The range key (<c>range_yards</c> vs <c>range_meters</c>) follows the profile's
/// <see cref="Units.Range"/>; <see cref="BallisticProfile"/> writes the correct one.
/// </summary>
public sealed record BallisticRow(
    double Range,
    double ComeupDistance,
    double ComeupAngle,
    double? ComeupMradAngle = null,
    double? DriftInches = null);
