using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using BridgerBallistics.Model;

namespace BridgerBallistics.Validation;

/// <summary>
/// How serious a <see cref="ValidationIssue"/> is. An Error is a hard rejection on
/// the watch side; a Warning is accepted (Bridger imports but flags it).
/// </summary>
public enum ValidationSeverity { Error, Warning }

/// <summary>A single problem found while validating a profile.</summary>
public sealed record ValidationIssue(ValidationSeverity Severity, string? Field, string Message)
{
    public override string ToString()
    {
        var tag = Severity == ValidationSeverity.Error ? "error" : "warning";
        return Field is not null ? $"[{tag}] {Field}: {Message}" : $"[{tag}] {Message}";
    }
}

/// <summary>The outcome of validating a profile, listing every issue found.</summary>
public sealed class ValidationResult
{
    public IReadOnlyList<ValidationIssue> Issues { get; }

    public ValidationResult(IReadOnlyList<ValidationIssue> issues) => Issues = issues;

    public IReadOnlyList<ValidationIssue> Errors =>
        Issues.Where(i => i.Severity == ValidationSeverity.Error).ToList();

    public IReadOnlyList<ValidationIssue> Warnings =>
        Issues.Where(i => i.Severity == ValidationSeverity.Warning).ToList();

    /// <summary>true when there are no blocking errors. Warnings do not affect this.</summary>
    public bool IsValid => !Issues.Any(i => i.Severity == ValidationSeverity.Error);

    public override string ToString() =>
        Issues.Count == 0 ? "Valid (no issues)." : string.Join("\n", Issues.Select(i => i.ToString()));
}

/// <summary>
/// Validates Bridger ballistic profiles against the same rules the Bridger app
/// applies on import:
/// reject if not valid JSON; reject if any of <c>chart_id</c>, <c>units</c>,
/// <c>range_settings</c>, <c>ballistic_table</c> is missing; reject a non-numeric
/// value in a numeric field; warn (accept) on an interval_count/row-count mismatch.
/// </summary>
public static class ProfileValidator
{
    // ── Model validation ─────────────────────────────────────────────────────────

    public static ValidationResult Validate(BallisticProfile profile)
    {
        var issues = new List<ValidationIssue>();

        if (string.IsNullOrWhiteSpace(profile.ChartId))
            issues.Add(new ValidationIssue(ValidationSeverity.Warning, "chart_id", "chart_id is empty."));

        if (profile.Table.Count == 0)
            issues.Add(new ValidationIssue(ValidationSeverity.Warning, "ballistic_table",
                "ballistic_table is empty; the watch will have no rows to show."));

        void CheckFinite(double v, string field)
        {
            if (double.IsNaN(v) || double.IsInfinity(v))
                issues.Add(new ValidationIssue(ValidationSeverity.Error, field, "value is not finite (NaN or infinity)."));
        }

        for (var i = 0; i < profile.Table.Count; i++)
        {
            var row = profile.Table[i];
            var prefix = $"ballistic_table[{i}]";
            CheckFinite(row.Range, $"{prefix}.{profile.Units.Range.RowKey()}");
            CheckFinite(row.ComeupDistance, $"{prefix}.Comeup_distance");
            CheckFinite(row.ComeupAngle, $"{prefix}.comeup_angle");
            if (row.ComeupMradAngle.HasValue) CheckFinite(row.ComeupMradAngle.Value, $"{prefix}.comeup_mrad_angle");
            if (row.DriftInches.HasValue) CheckFinite(row.DriftInches.Value, $"{prefix}.drift_in");
        }

        if (profile.Bullet is not null)
        {
            CheckFinite(profile.Bullet.WeightGrains, "ammunition.bullet.weight_grains");
            CheckFinite(profile.Bullet.MuzzleVelocityFps, "ammunition.bullet.muzzle_velocity_fps");
        }

        if (profile.RangeSettings.IntervalCount != profile.Table.Count)
            issues.Add(new ValidationIssue(ValidationSeverity.Warning, "range_settings.interval_count",
                $"interval_count ({profile.RangeSettings.IntervalCount}) does not match the number of rows " +
                $"({profile.Table.Count}). Bridger will accept the profile but flag the mismatch."));

        return new ValidationResult(issues);
    }

    // ── Raw-JSON validation ──────────────────────────────────────────────────────

    public static ValidationResult Validate(byte[] jsonData)
    {
        var issues = new List<ValidationIssue>();

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(jsonData);
        }
        catch (JsonException e)
        {
            return new ValidationResult(new List<ValidationIssue>
            {
                new(ValidationSeverity.Error, null, "Not valid JSON: " + e.Message),
            });
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return new ValidationResult(new List<ValidationIssue>
                {
                    new(ValidationSeverity.Error, null, "Top-level JSON value must be an object."),
                });

            foreach (var key in new[] { "chart_id", "units", "range_settings", "ballistic_table" })
                if (!root.TryGetProperty(key, out _))
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, key, "Required field is missing."));

            if (root.TryGetProperty("chart_id", out var cid))
            {
                if (cid.ValueKind != JsonValueKind.String)
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, "chart_id", "Must be a string."));
                else if (string.IsNullOrWhiteSpace(cid.GetString()))
                    issues.Add(new ValidationIssue(ValidationSeverity.Warning, "chart_id", "chart_id is empty."));
            }

            int? intervalCount = null;
            if (root.TryGetProperty("range_settings", out var rs))
            {
                if (rs.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in new[]
                             {
                                 "start_length", "end_length", "interval_length",
                                 "interval_count", "zero_range_length", "table_display_range_length",
                             })
                    {
                        if (rs.TryGetProperty(field, out var val))
                        {
                            if (val.ValueKind == JsonValueKind.Number)
                            {
                                if (field == "interval_count") intervalCount = (int)val.GetDouble();
                            }
                            else
                            {
                                issues.Add(new ValidationIssue(ValidationSeverity.Error, "range_settings." + field, "Must be a number."));
                            }
                        }
                    }
                }
                else
                {
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, "range_settings", "Must be an object."));
                }
            }

            if (root.TryGetProperty("units", out var units))
            {
                if (units.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in new[] { "range", "Comeup_linear", "Comeup_angle_unit" })
                        if (units.TryGetProperty(field, out var val) && val.ValueKind != JsonValueKind.String)
                            issues.Add(new ValidationIssue(ValidationSeverity.Error, "units." + field, "Must be a string."));
                }
                else
                {
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, "units", "Must be an object."));
                }
            }

            var rowCount = 0;
            if (root.TryGetProperty("ballistic_table", out var table))
            {
                if (table.ValueKind == JsonValueKind.Array)
                {
                    var i = 0;
                    foreach (var row in table.EnumerateArray())
                    {
                        var prefix = $"ballistic_table[{i}]";
                        if (row.ValueKind != JsonValueKind.Object)
                        {
                            issues.Add(new ValidationIssue(ValidationSeverity.Error, prefix, "Row must be an object."));
                            i++;
                            continue;
                        }

                        if (!row.TryGetProperty("range_yards", out _) && !row.TryGetProperty("range_meters", out _))
                            issues.Add(new ValidationIssue(ValidationSeverity.Warning, prefix,
                                "Row has neither range_yards nor range_meters."));

                        foreach (var field in new[]
                                 {
                                     "range_yards", "range_meters", "Comeup_distance",
                                     "comeup_angle", "comeup_mrad_angle", "drift_in",
                                 })
                            if (row.TryGetProperty(field, out var val) && val.ValueKind != JsonValueKind.Number)
                                issues.Add(new ValidationIssue(ValidationSeverity.Error, $"{prefix}.{field}", "Must be a number."));

                        i++;
                    }
                    rowCount = i;
                }
                else
                {
                    issues.Add(new ValidationIssue(ValidationSeverity.Error, "ballistic_table", "Must be an array."));
                }
            }

            if (root.TryGetProperty("ammunition", out var ammo) && ammo.ValueKind == JsonValueKind.Object
                && ammo.TryGetProperty("bullet", out var bullet) && bullet.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in new[] { "weight_grains", "muzzle_velocity_fps" })
                    if (bullet.TryGetProperty(field, out var val) && val.ValueKind != JsonValueKind.Number)
                        issues.Add(new ValidationIssue(ValidationSeverity.Error, "ammunition.bullet." + field, "Must be a number."));
            }

            if (intervalCount.HasValue && intervalCount.Value != rowCount)
                issues.Add(new ValidationIssue(ValidationSeverity.Warning, "range_settings.interval_count",
                    $"interval_count ({intervalCount.Value}) does not match the number of rows ({rowCount}). " +
                    "Bridger will accept the profile but flag the mismatch."));
        }

        return new ValidationResult(issues);
    }
}
