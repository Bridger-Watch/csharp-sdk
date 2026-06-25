using System.Text;
using System.Text.Json;
using BridgerBallistics.Model;
using Xunit;

namespace BridgerBallistics.Tests;

public class EncodingTests
{
    [Fact]
    public void EmitsExactWireKeys()
    {
        var json = Encoding.UTF8.GetString(TestSupport.SampleProfile().ToJson(false));
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("chart_id", out _));
        Assert.True(root.TryGetProperty("units", out var units));
        Assert.True(root.TryGetProperty("range_settings", out var rs));
        Assert.True(root.TryGetProperty("weapon_system", out var ws));
        Assert.True(root.TryGetProperty("ammunition", out var am));
        Assert.True(root.TryGetProperty("ballistic_table", out var table));

        Assert.Equal("yards", units.GetProperty("range").GetString());
        Assert.Equal("inches", units.GetProperty("Comeup_linear").GetString());
        Assert.Equal("MOA", units.GetProperty("Comeup_angle_unit").GetString());

        Assert.True(rs.TryGetProperty("start_length", out _));
        Assert.True(rs.TryGetProperty("table_display_range_length", out _));

        var rifle = ws.GetProperty("rifle");
        Assert.Equal("300 PRC", rifle.GetProperty("caliber").GetString());
        Assert.Equal("Rifle Model", rifle.GetProperty("Name").GetString()); // capital N

        var bullet = am.GetProperty("bullet");
        Assert.Equal(225, bullet.GetProperty("weight_grains").GetInt32());
        Assert.Equal(2810, bullet.GetProperty("muzzle_velocity_fps").GetInt32());

        var row0 = table[0];
        Assert.True(row0.TryGetProperty("range_yards", out _));
        Assert.True(row0.TryGetProperty("Comeup_distance", out _)); // capital C
        Assert.True(row0.TryGetProperty("comeup_angle", out _));    // lowercase c
    }

    [Fact]
    public void CanonicalNumbersHaveNoTrailingDecimal()
    {
        var json = Encoding.UTF8.GetString(TestSupport.SampleProfile().ToJson(false));
        Assert.Contains("\"weight_grains\":225", json);
        Assert.DoesNotContain("225.0", json);
    }

    [Fact]
    public void MetersProfileUsesRangeMetersRowKey()
    {
        var p = TestSupport.SampleProfile() with { Units = new Units(RangeUnit.Meters) };
        var json = Encoding.UTF8.GetString(p.ToJson(false));
        using var doc = JsonDocument.Parse(json);
        var row0 = doc.RootElement.GetProperty("ballistic_table")[0];
        Assert.True(row0.TryGetProperty("range_meters", out _));
        Assert.False(row0.TryGetProperty("range_yards", out _));
    }

    [Fact]
    public void RoundTripsThroughFromJson()
    {
        var original = TestSupport.SampleProfile();
        var decoded = BallisticProfile.FromJson(original.ToJson(false));
        Assert.Equal(original.ChartId, decoded.ChartId);
        Assert.Equal(original.Rifle, decoded.Rifle);
        Assert.Equal(original.Bullet, decoded.Bullet);
        Assert.Equal(original.RangeSettings, decoded.RangeSettings);
        Assert.Equal(original.Table.Count, decoded.Table.Count);
        Assert.Equal(original.Table[0], decoded.Table[0]);
    }
}
