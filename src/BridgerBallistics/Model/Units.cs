using System;

namespace BridgerBallistics.Model;

/// <summary>
/// Distance unit used for ranges. Also determines the per-row range key in the
/// emitted JSON (<c>range_yards</c> for Yards, <c>range_meters</c> for Meters).
/// </summary>
public enum RangeUnit { Yards, Meters }

/// <summary>Linear unit for the come-up / drop column (<c>Comeup_distance</c>).</summary>
public enum LinearUnit { Inches, Centimeters }

/// <summary>Angular unit for the come-up column (<c>comeup_angle</c>).</summary>
public enum AngleUnit { Moa, Mrad }

internal static class UnitWire
{
    internal static string Wire(this RangeUnit u) => u == RangeUnit.Meters ? "meters" : "yards";
    internal static string RowKey(this RangeUnit u) => u == RangeUnit.Meters ? "range_meters" : "range_yards";
    internal static string Wire(this LinearUnit u) => u == LinearUnit.Centimeters ? "cm" : "inches";
    internal static string Wire(this AngleUnit u) => u == AngleUnit.Mrad ? "MRAD" : "MOA";

    internal static RangeUnit RangeFromWire(string? s) =>
        string.Equals(s, "meters", StringComparison.OrdinalIgnoreCase) ? RangeUnit.Meters : RangeUnit.Yards;

    internal static LinearUnit LinearFromWire(string? s) =>
        string.Equals(s, "cm", StringComparison.OrdinalIgnoreCase) ? LinearUnit.Centimeters : LinearUnit.Inches;

    internal static AngleUnit AngleFromWire(string? s) =>
        string.Equals(s, "MRAD", StringComparison.OrdinalIgnoreCase) ? AngleUnit.Mrad : AngleUnit.Moa;
}

/// <summary>
/// The <c>units</c> block of a Bridger ballistic profile. Maps to the
/// (intentionally mixed-case) Bridger keys: <c>range</c>, <c>Comeup_linear</c>,
/// <c>Comeup_angle_unit</c>.
/// </summary>
public sealed record Units(
    RangeUnit Range = RangeUnit.Yards,
    LinearUnit ComeupLinear = LinearUnit.Inches,
    AngleUnit ComeupAngle = AngleUnit.Moa);
