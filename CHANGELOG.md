# Changelog

All notable changes to BridgerBallistics (C#) are documented here. This project
adheres to [Semantic Versioning](https://semver.org).

## [1.0.0] — 2026-06

Initial release. C#/.NET counterpart of the **BridgerBallistics** (Swift) and
**BridgerAndroidBallistics** (Kotlin) SDKs — emits the identical wire format
consumed by the Bridger app (iOS and Android) and the Bridger Watch. Suitable for
.NET MAUI and Xamarin apps.

### Added
- `Bridger` facade — one entry point for JSON, validation, and all delivery artifacts.
- `BallisticProfile` model with type-safe C# names mapping to Bridger's exact
  (mixed-case) wire keys; optional `Rifle` / `Bullet`; unit-aware row range key
  (`range_yards` / `range_meters`); `ToJson` / `FromJson`.
- Delivery **Path 1** (deep link `bridgerwatch://import-ballistics`): `ImportUrl(...)`
  returns the URL for `Launcher.OpenAsync` (MAUI) or `UIApplication.OpenUrl` (Xamarin.iOS).
- Delivery **Path 2** (share sheet): `PrepareShareFile(...)` returns a temp file path
  for `Share.RequestAsync` / `UIActivityViewController`.
- Delivery **Path 3** (manual file): `ExportFile(...)`.
- Four payload encodings — `RawJson`, `Base64Json`, `GzipBase64`, `ZipBase64` —
  with self-contained gzip and zip writers (BCL `System.IO.Compression`, no
  third-party dependencies). The zip writer keeps sizes in the local header (no
  streaming data descriptor) so the Bridger receiver accepts it.
- Pre-flight validation (`Validate(...)`, `ValidationResult`) mirroring Bridger's
  accept / reject / warn rules.
- Strict RFC 3986 percent-escaping of URL query values so base64 payloads survive
  both percent- and form-decoding intact.
- "Bring your own JSON" variants of every method.
- xUnit test suite (`EncodingTests`, `ValidationTests`, `ImportUrlBuilderTests`,
  `PayloadCodecTests`) and documentation (`README.md`, `USAGE.md`, `Examples/`).

### Notes
- Targets `net8.0`; the core has no MAUI dependency, so the launch/share call is
  made by the host app (kept framework-agnostic on purpose).

[1.0.0]: https://github.com/your-org/BridgerCSharp/releases/tag/1.0.0
