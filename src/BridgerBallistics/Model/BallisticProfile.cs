using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using BridgerBallistics.Support;

namespace BridgerBallistics.Model;

/// <summary>
/// A single-weapon Bridger ballistic profile — the type-safe representation of the
/// JSON document the Bridger app (iOS and Android) consumes. Build one, hand it to
/// <see cref="Bridger"/>, and the SDK produces the exact JSON, encodes it, and
/// delivers it — you never touch the mixed-case keys, base64, or URL escaping.
///
/// Mapping to the wire format:
/// <list type="bullet">
/// <item><see cref="ChartId"/> → <c>chart_id</c></item>
/// <item><see cref="Units"/> → <c>units</c></item>
/// <item><see cref="RangeSettings"/> → <c>range_settings</c></item>
/// <item><see cref="Rifle"/> → <c>weapon_system.rifle</c> (omitted when null)</item>
/// <item><see cref="Bullet"/> → <c>ammunition.bullet</c> (omitted when null)</item>
/// <item><see cref="Table"/> → <c>ballistic_table</c></item>
/// </list>
/// </summary>
public sealed record BallisticProfile
{
    public string ChartId { get; init; }
    public Units Units { get; init; }
    public RangeSettings RangeSettings { get; init; }
    public Rifle? Rifle { get; init; }
    public Bullet? Bullet { get; init; }
    public IReadOnlyList<BallisticRow> Table { get; init; }

    public BallisticProfile(
        string chartId,
        RangeSettings rangeSettings,
        IReadOnlyList<BallisticRow> table,
        Units? units = null,
        Rifle? rifle = null,
        Bullet? bullet = null)
    {
        ChartId = chartId;
        Units = units ?? new Units();
        RangeSettings = rangeSettings;
        Rifle = rifle;
        Bullet = bullet;
        Table = table;
    }

    internal JsonObj Encode()
    {
        var root = new JsonObj
        {
            { "chart_id", ChartId },
            { "units", new JsonObj
                {
                    { "range", Units.Range.Wire() },
                    { "Comeup_linear", Units.ComeupLinear.Wire() },
                    { "Comeup_angle_unit", Units.ComeupAngle.Wire() },
                }
            },
            { "range_settings", new JsonObj
                {
                    { "start_length", RangeSettings.Start },
                    { "end_length", RangeSettings.End },
                    { "interval_length", RangeSettings.Interval },
                    { "interval_count", RangeSettings.IntervalCount },
                    { "zero_range_length", RangeSettings.ZeroRange },
                    { "table_display_range_length", RangeSettings.TableDisplayRange },
                }
            },
        };

        if (Rifle is not null)
            root.Add("weapon_system", new JsonObj
            {
                { "rifle", new JsonObj { { "caliber", Rifle.Caliber }, { "Name", Rifle.Name } } }
            });

        if (Bullet is not null)
            root.Add("ammunition", new JsonObj
            {
                { "bullet", new JsonObj
                    {
                        { "manufacturer", Bullet.Manufacturer },
                        { "model", Bullet.Model },
                        { "weight_grains", Bullet.WeightGrains },
                        { "muzzle_velocity_fps", Bullet.MuzzleVelocityFps },
                    }
                }
            });

        var rows = new List<object?>();
        foreach (var r in Table) rows.Add(EncodeRow(r));
        root.Add("ballistic_table", rows);
        return root;
    }

    private JsonObj EncodeRow(BallisticRow r)
    {
        var m = new JsonObj
        {
            { Units.Range.RowKey(), r.Range },
            { "Comeup_distance", r.ComeupDistance },
            { "comeup_angle", r.ComeupAngle },
        };
        if (r.ComeupMradAngle.HasValue) m.Add("comeup_mrad_angle", r.ComeupMradAngle.Value);
        if (r.DriftInches.HasValue) m.Add("drift_in", r.DriftInches.Value);
        return m;
    }

    /// <summary>Serializes this profile to the exact JSON bytes Bridger consumes.</summary>
    /// <param name="pretty">true for indented, key-sorted output (files/debug); false for compact (URLs).</param>
    public byte[] ToJson(bool pretty = false) => Encoding.UTF8.GetBytes(Json.Serialize(Encode(), pretty));

    /// <summary>Decodes Bridger profile JSON back into a <see cref="BallisticProfile"/>.</summary>
    public static BallisticProfile FromJson(string json) => FromJson(Encoding.UTF8.GetBytes(json));

    /// <summary>Decodes Bridger profile JSON back into a <see cref="BallisticProfile"/>.</summary>
    public static BallisticProfile FromJson(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Top-level JSON value must be an object.");

        var chartId = root.TryGetProperty("chart_id", out var cid) && cid.ValueKind == JsonValueKind.String
            ? cid.GetString() ?? "" : "";

        var units = new Units();
        if (root.TryGetProperty("units", out var u) && u.ValueKind == JsonValueKind.Object)
            units = new Units(
                UnitWire.RangeFromWire(GetStr(u, "range")),
                UnitWire.LinearFromWire(GetStr(u, "Comeup_linear")),
                UnitWire.AngleFromWire(GetStr(u, "Comeup_angle_unit")));

        if (!root.TryGetProperty("range_settings", out var rs) || rs.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("range_settings is missing.");
        var settings = new RangeSettings(
            GetInt(rs, "start_length"), GetInt(rs, "end_length"), GetInt(rs, "interval_length"),
            GetInt(rs, "interval_count"), GetInt(rs, "zero_range_length"), GetInt(rs, "table_display_range_length"));

        Rifle? rifle = null;
        if (root.TryGetProperty("weapon_system", out var ws) && ws.ValueKind == JsonValueKind.Object
            && ws.TryGetProperty("rifle", out var rf) && rf.ValueKind == JsonValueKind.Object)
            rifle = new Rifle(GetStr(rf, "caliber") ?? "", GetStr(rf, "Name") ?? GetStr(rf, "name") ?? "");

        Bullet? bullet = null;
        if (root.TryGetProperty("ammunition", out var am) && am.ValueKind == JsonValueKind.Object
            && am.TryGetProperty("bullet", out var bl) && bl.ValueKind == JsonValueKind.Object)
            bullet = new Bullet(GetStr(bl, "manufacturer") ?? "", GetStr(bl, "model") ?? "",
                GetDouble(bl, "weight_grains"), GetDouble(bl, "muzzle_velocity_fps"));

        var rows = new List<BallisticRow>();
        if (root.TryGetProperty("ballistic_table", out var tbl) && tbl.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in tbl.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object) continue;
                double range;
                if (row.TryGetProperty("range_yards", out var ry) && ry.ValueKind == JsonValueKind.Number) range = ry.GetDouble();
                else if (row.TryGetProperty("range_meters", out var rm) && rm.ValueKind == JsonValueKind.Number) range = rm.GetDouble();
                else throw new ArgumentException("Row is missing both range_yards and range_meters.");
                rows.Add(new BallisticRow(
                    range,
                    GetDouble(row, "Comeup_distance"),
                    GetDouble(row, "comeup_angle"),
                    GetNullableDouble(row, "comeup_mrad_angle"),
                    GetNullableDouble(row, "drift_in")));
            }
        }

        return new BallisticProfile(chartId, settings, rows, units, rifle, bullet);
    }

    private static string? GetStr(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int GetInt(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? (int)v.GetDouble() : 0;

    private static double GetDouble(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0.0;

    private static double? GetNullableDouble(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : (double?)null;
}
