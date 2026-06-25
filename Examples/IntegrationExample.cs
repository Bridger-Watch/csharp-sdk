//
//  IntegrationExample.cs
//  BridgerBallistics (C#) — REFERENCE ONLY
//
//  This file is NOT part of the library project and is NOT compiled by the build.
//  It's a copy-paste reference showing how a partner .NET MAUI app (using
//  "Company" as a stand-in) would integrate the BridgerBallistics C# SDK. Drop the
//  relevant pieces into your own app and adjust to your data model.
//
//  The launch / share calls below use .NET MAUI's Microsoft.Maui.ApplicationModel
//  (Launcher, Share) — available in any MAUI app. For Xamarin.iOS the equivalents
//  are UIApplication.SharedApplication.OpenUrl(new NSUrl(url)) and UIActivityViewController.
//

using System.Collections.Generic;
using System.Threading.Tasks;
using BridgerBallistics;
using BridgerBallistics.Model;
using BridgerBallistics.Transfer;
using Microsoft.Maui.ApplicationModel;        // Launcher
using Microsoft.Maui.ApplicationModel.DataTransfer; // Share, ShareFileRequest, ShareFile

namespace Company.Integration;

// 1. Your app's existing model (example).
public record CompanyPoint(double RangeYards, double DropInches, double ElevationMoa, double? WindDriftInches);

public record CompanySolution(
    string Name,
    string Caliber,
    string Rifle,
    string BulletModel,
    double BulletGrains,
    double MuzzleVelocityFps,
    int ZeroYards,
    IReadOnlyList<CompanyPoint> Points);

public static class CompanyIntegration
{
    // 2. Map it to a BallisticProfile (do this once).
    public static BallisticProfile ToBridgerProfile(this CompanySolution s)
    {
        var rows = new List<BallisticRow>();
        foreach (var p in s.Points)
            rows.Add(new BallisticRow(
                range: p.RangeYards,
                comeupDistance: p.DropInches,
                comeupAngle: p.ElevationMoa,
                comeupMradAngle: null,             // include if you compute MRAD
                driftInches: p.WindDriftInches));

        var interval = s.Points.Count > 1
            ? (int)(s.Points[1].RangeYards - s.Points[0].RangeYards)
            : 1;

        return new BallisticProfile(
            chartId: s.Name,
            rangeSettings: RangeSettings.FromRowCount(
                start: s.Points.Count > 0 ? (int)s.Points[0].RangeYards : 0,
                end: s.Points.Count > 0 ? (int)s.Points[^1].RangeYards : 0,
                interval: interval,
                rowCount: rows.Count,
                zeroRange: s.ZeroYards,
                tableDisplayRange: s.ZeroYards),
            table: rows,
            units: new Units(RangeUnit.Yards, LinearUnit.Inches, AngleUnit.Moa),
            rifle: new Rifle(s.Caliber, s.Rifle),
            bullet: new Bullet("Company", s.BulletModel, s.BulletGrains, s.MuzzleVelocityFps));
    }

    // 3. Send it.
    public static async Task SendToBridgerAsync(CompanySolution solution)
    {
        var profile = solution.ToBridgerProfile();

        // Surface blocking problems in your own UI first (ImportUrl also validates).
        var validation = Bridger.Validate(profile);
        if (!validation.IsValid)
        {
            // Show validation.Errors to the user.
            return;
        }

        try
        {
            // Path 1 — deep link. Launcher returns false if nothing can open the URL
            // (e.g. Bridger not installed); fall back to the share sheet.
            var url = Bridger.ImportUrl(profile, slot: BridgerSlot.Slot0);
            var launched = await Launcher.Default.TryOpenAsync(url);
            if (!launched)
            {
                // Path 2 — share-sheet fallback.
                var path = Bridger.PrepareShareFile(profile);
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Send ballistic profile to Bridger",
                    File = new ShareFile(path),
                });
            }
        }
        catch (BridgerException)
        {
            // e.Message is partner-friendly (validation / payload-too-large / file write).
        }
    }

    // 4. Or: you already have Bridger-format JSON.
    public static async Task SendExistingJsonAsync(byte[] jsonBytes)
    {
        if (!Bridger.Validate(jsonBytes).IsValid) return;
        var url = Bridger.ImportUrl(jsonBytes, slot: BridgerSlot.Slot0);
        await Launcher.Default.TryOpenAsync(url);
    }
}
