namespace BridgerBallistics.Model;

/// <summary>
/// Rifle metadata, emitted under <c>weapon_system.rifle</c>. Optional but
/// recommended. The display name maps to the capitalized wire key <c>Name</c>.
/// </summary>
public sealed record Rifle(string Caliber, string Name);

/// <summary>
/// Bullet / load metadata, emitted under <c>ammunition.bullet</c>. Optional but
/// recommended. Maps to <c>manufacturer</c>, <c>model</c>, <c>weight_grains</c>,
/// <c>muzzle_velocity_fps</c>.
/// </summary>
public sealed record Bullet(
    string Manufacturer,
    string Model,
    double WeightGrains,
    double MuzzleVelocityFps);
