namespace Moba.Server.Content;

public abstract record ContentDefinition
{
    public string SchemaVersion { get; init; } = "1.0";
    public required string Type { get; init; }
    public required string Id { get; init; }
    public int ContentVersion { get; init; } = 1;
}

public sealed record CostDefinition
{
    public required string Resource { get; init; }
    public required double Amount { get; init; }
}

public sealed record EffectDefinition
{
    public required string Type { get; init; }
    public string? DamageType { get; init; }
    public double? Base { get; init; }
    public double? Scaling { get; init; }
    public double? Duration { get; init; }
}

public sealed record HeroDefinition : ContentDefinition
{
    public required string StyleRef { get; init; }
    public required string VisualTemplateRef { get; init; }
    public required string Role { get; init; }
    public string? Lane { get; init; }
    public required IReadOnlyDictionary<string, double> Stats { get; init; }
    public required IReadOnlyList<string> Abilities { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
}

public sealed record AbilityDefinition : ContentDefinition
{
    public required string AbilitySlot { get; init; }
    public required string Targeting { get; init; }
    public double? Range { get; init; }
    public double? Radius { get; init; }
    public double? CastTime { get; init; }
    public required double Cooldown { get; init; }
    public required CostDefinition Cost { get; init; }
    public required IReadOnlyList<EffectDefinition> Effects { get; init; }
}

public sealed record ItemDefinition : ContentDefinition
{
    public required string Category { get; init; }
    public string? Rarity { get; init; }
    public required int Price { get; init; }
    public int? SellPrice { get; init; }
    public required IReadOnlyDictionary<string, double> Stats { get; init; }
    public object? Passive { get; init; }
    public object? Active { get; init; }
    public IReadOnlyList<string>? BuildsFrom { get; init; }
    public required IReadOnlyDictionary<string, string?> Assets { get; init; }
}

public sealed record MinionDefinition : ContentDefinition
{
    public required string MinionType { get; init; }
    public required string StyleRef { get; init; }
    public required IReadOnlyDictionary<string, double> Stats { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
}

public sealed record MonsterDefinition : ContentDefinition
{
    public required string StyleRef { get; init; }
    public required string CampType { get; init; }
    public required IReadOnlyDictionary<string, double> Stats { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
}

public sealed record JungleCampDefinition : ContentDefinition
{
    public required string CampType { get; init; }
    public required double RespawnInterval { get; init; }
    public required IReadOnlyList<string> Composition { get; init; }
    public string? Buff { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
}

public sealed record TowerDefinition : ContentDefinition
{
    public required string TowerType { get; init; }
    public required string StyleRef { get; init; }
    public required IReadOnlyDictionary<string, double> Stats { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
}

public sealed record MapSizeDefinition
{
    public double? Width { get; init; }
    public double? Depth { get; init; }
    public string? Unit { get; init; }
}

public sealed record MapDefinition : ContentDefinition
{
    public required string StyleRef { get; init; }
    public required IReadOnlyList<string> Lanes { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Gameplay { get; init; }
    public required IReadOnlyDictionary<string, string> Assets { get; init; }
    public MapSizeDefinition? MapSize { get; init; }
    public IReadOnlyDictionary<string, string>? HeroSpawnPoints { get; init; }
}

public sealed record StyleDefinition
{
    public required string Id { get; init; }
    public required string Version { get; init; }
    public string? Status { get; init; }
}

public sealed record WaveLaneDefinition
{
    public required string Lane { get; init; }
    public required IReadOnlyList<string> Composition { get; init; }
    public required WaveScalingDefinition Scaling { get; init; }
}

public sealed record WaveScalingDefinition
{
    public required double HealthPerWave { get; init; }
    public required double AttackPerWave { get; init; }
}

public sealed record WaveDefinition : ContentDefinition
{
    public required double FirstSpawnTime { get; init; }
    public required double Interval { get; init; }
    public required IReadOnlyList<WaveLaneDefinition> Lanes { get; init; }
}
