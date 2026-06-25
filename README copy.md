# BridgerBallistics (C#)

A drop-in **.NET** SDK for sending a ballistic profile from your app to the
**Bridger app**, which forwards it to the **Bridger Watch**. C# builds native iOS
and Android apps through **.NET MAUI** (and legacy **Xamarin**), so this SDK lets
a C#/.NET ballistics app integrate with Bridger exactly like the native Swift and
Kotlin SDKs.

You build a profile (or hand us JSON you already have) and call one method. The
SDK produces the exact JSON Bridger expects, handles all four payload encodings,
base64, strict URL escaping, and pre-flight validation. You never touch the wire
format yourself.

This is the C# counterpart of the **BridgerBallistics** (Swift) and
**BridgerAndroidBallistics** (Kotlin) SDKs; all three emit the identical wire
format, so a profile from any of them is byte-compatible with both the iOS and
Android Bridger apps.

- **Zero third-party dependencies.** BCL only (`System.Text.Json`,
  `System.IO.Compression`, `System.Convert`).
- **One call.** `using BridgerBallistics;` → `Bridger.ImportUrl(profile)` →
  hand the URL to your platform's launcher.
- **Validates before it sends**, so a malformed profile fails in your app with a
  clear message instead of being rejected on the watch.

---

## Requirements

| | |
|---|---|
| Target framework | `net8.0` (consumed by `net8.0-ios`, `net8.0-android`, MAUI, or any .NET 8 app) |
| Language | C# 12 |
| UI frameworks | .NET MAUI (recommended) or Xamarin.iOS/Android |

The core (model, validation, JSON, encoding, URL building) is platform-agnostic
`net8.0` — no MAUI dependency — so it also unit-tests on plain .NET. The single
call that *launches* Bridger or opens the share sheet is made by your app using
your framework's API (examples below).

---

## Installation

**As a project reference** (drop the `src/BridgerBallistics` project into your
solution):

```xml
<ItemGroup>
  <ProjectReference Include="..\BridgerCSharp\src\BridgerBallistics\BridgerBallistics.csproj" />
</ItemGroup>
```

**As a NuGet package** (if distributed): `dotnet add package BridgerBallistics`.

---

## Quick start

```csharp
using BridgerBallistics;
using BridgerBallistics.Model;
using BridgerBallistics.Transfer;
using Microsoft.Maui.ApplicationModel;   // Launcher (MAUI)

var profile = new BallisticProfile(
    chartId: "Rifle Model · 300 PRC · 225 Match",
    rangeSettings: RangeSettings.FromRowCount(start: 100, end: 500, interval: 5, rowCount: myRows.Count),
    table: myRows.Select(r => new BallisticRow(r.Yards, r.DropInches, r.Moa)).ToList(),
    units: new Units(RangeUnit.Yards, LinearUnit.Inches, AngleUnit.Moa),
    rifle: new Rifle("300 PRC", "Rifle Model"),
    bullet: new Bullet("Bullet Maker", "Match 225", 225, 2810));

// Validated, base64-encoded, correctly escaped — then opened by MAUI's Launcher.
var url = Bridger.ImportUrl(profile, slot: BridgerSlot.Slot0);
await Launcher.Default.TryOpenAsync(url);
```

That's the whole integration. Everything below is detail for when you need it.

---

## The three delivery paths

Bridger accepts a profile by any of three mechanisms. **You only need one.** The
SDK produces the artifact for each; your app makes the final platform call.

### Path 1 — Deep link (`bridgerwatch://`) *(recommended)*

The SDK builds the URL; you open it.

- **MAUI:** `await Launcher.Default.TryOpenAsync(Bridger.ImportUrl(profile, slot: BridgerSlot.Slot0));`
- **Xamarin.iOS:** `UIApplication.SharedApplication.OpenUrl(new NSUrl(Bridger.ImportUrl(profile)));`

`TryOpenAsync` returns `false` when nothing can open the URL (e.g. Bridger isn't
installed) — fall back to Path 2.

### Path 2 — Share sheet

The SDK writes a temp `.json` and returns its path; you share it.

```csharp
var path = Bridger.PrepareShareFile(profile);
await Share.Default.RequestAsync(new ShareFileRequest
{
    Title = "Send ballistic profile to Bridger",
    File  = new ShareFile(path),
});
```

The user taps **Bridger** in the share sheet to import.

### Path 3 — Write a file the user imports manually

```csharp
var docs = FileSystem.AppDataDirectory; // or any user-reachable directory
var file = Bridger.ExportFile(profile, docs, filename: "bdata0.json");
// Tell the user to open Bridger and import this .json file.
```

---

## Bringing your own JSON

If your app (or server) already produces Bridger-format JSON, pass the bytes —
they're used verbatim:

```csharp
byte[] jsonBytes = ...;                       // your Bridger-format JSON

var result = Bridger.Validate(jsonBytes);     // validate the way Bridger will
if (!result.IsValid) { /* show result.Errors */ return; }

var url = Bridger.ImportUrl(jsonBytes, slot: BridgerSlot.Slot0);
await Launcher.Default.TryOpenAsync(url);
```

---

## Validation

Validation runs automatically before any `ImportUrl` / `ExportFile` /
`PrepareShareFile` (pass `validate: false` to skip). It mirrors the rules Bridger
applies on the watch side:

- **Errors (block the transfer):** not valid JSON; missing `chart_id`, `units`,
  `range_settings`, or `ballistic_table`; a non-numeric value in a numeric field.
- **Warnings (accepted, but flagged):** `ballistic_table` length ≠
  `interval_count`; empty table; empty `chart_id`.

```csharp
var result = Bridger.Validate(profile);
bool ok = result.IsValid;          // false if any errors
result.Errors;                     // blocking issues
result.Warnings;                   // non-blocking issues
result.ToString();                 // human-readable summary
```

A blocked send throws `ValidationFailedException`, whose `Result` lists every
issue so you can surface them all at once.

---

## Payload encodings (Path 1)

The `data` value can be packed four ways; Bridger auto-detects which.
`Base64Json` is the default.

| `PayloadEncoding` | What it sends |
|---|---|
| `RawJson` | the JSON text |
| `Base64Json` | base64 of the JSON *(default)* |
| `GzipBase64` | base64 of a gzip archive (smaller URL) |
| `ZipBase64` | base64 of a one-entry zip (smaller URL) |

```csharp
var url = Bridger.ImportUrl(profile, encoding: PayloadEncoding.GzipBase64);
```

If the URL exceeds the limit you'll get `PayloadTooLargeException` — use the
share sheet instead. (The gzip/zip writers emit sizes in the local header, no
streaming data descriptor, exactly as the Bridger receiver requires.)

---

## Slots

The watch holds up to four profiles (`bdata0.json` … `bdata3.json`):

```csharp
Bridger.ImportUrl(profile, slot: BridgerSlot.Slot2);  // overwrite slot 2
Bridger.ImportUrl(profile, slot: BridgerSlot.Auto);   // Bridger chooses (defaults to slot 0)
```

A pinned slot adds `slot=<n>&filename=bdata<n>.json` to the URL; `Auto` omits both.

---

## Error handling

Everything throws a subclass of `BridgerException`:

```csharp
try
{
    var url = Bridger.ImportUrl(profile);
    await Launcher.Default.TryOpenAsync(url);
}
catch (ValidationFailedException ex) { ShowIssues(ex.Result); }
catch (PayloadTooLargeException ex)  { OfferShareSheet(ex.UrlLength, ex.Limit); }
catch (BridgerException ex)          { Log(ex.Message); }
```

---

## How the URL is escaped (and why it's safe)

A base64 string can contain `+`, `/`, `=`. The SDK percent-escapes every query
value down to the RFC 3986 *unreserved* set, so those become `%2B`, `%2F`, `%3D`.
This decodes back to the identical base64 string under both ordinary
percent-decoding and `application/x-www-form-urlencoded` decoding — so the bytes
Bridger ultimately base64-decodes are byte-for-byte what the encoder produced.

---

## FAQ

**Which app receives the profile?**
The Bridger app (iOS or Android). It registers `bridgerwatch://import-ballistics`,
decodes the `data` payload, writes `bdata<slot>.json`, and syncs it to the watch
over BLE.

**Why doesn't the SDK call the launcher itself?**
To stay framework-agnostic and dependency-free. `Launcher`/`Share` live in the
MAUI app layer; the SDK hands you the URL or file and you make the one call.

**Can I see the JSON the SDK will send?**
Yes: `System.Text.Encoding.UTF8.GetString(Bridger.MakeJson(profile, pretty: true))`.

**Do I have to use the `BallisticProfile` model?**
No — see *Bringing your own JSON*.

---

## Support

Integration spec and questions: **Pat Murphy — pmurphyjam@gmail.com**.

See `USAGE.md` for an end-to-end walkthrough and `Examples/IntegrationExample.cs`
for a reference MAUI integration.

## License

Provided to integration partners under your integration agreement with Bridger.
See `LICENSE`.
