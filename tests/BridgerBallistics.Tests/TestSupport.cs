using System.Collections.Generic;
using BridgerBallistics.Model;

namespace BridgerBallistics.Tests;

internal static class TestSupport
{
    public static BallisticProfile SampleProfile()
    {
        var rows = new List<BallisticRow>
        {
            new(100, 0.0, 0.0, 0.0, 0.0),
            new(200, -6.1, -2.91, -0.85, 0.7),
            new(300, -22.4, -7.13, -2.07, 1.9),
            new(400, -50.9, -12.15, -3.53, 3.6),
            new(500, -94.0, -17.95, -5.22, 6.0),
        };
        return new BallisticProfile(
            chartId: "Rifle Model · 300 PRC · 225 Match",
            rangeSettings: RangeSettings.FromRowCount(100, 500, 100, rows.Count, 100, 100),
            table: rows,
            units: new Units(),
            rifle: new Rifle("300 PRC", "Rifle Model"),
            bullet: new Bullet("Bullet Maker", "Match 225", 225.0, 2810.0));
    }
}
