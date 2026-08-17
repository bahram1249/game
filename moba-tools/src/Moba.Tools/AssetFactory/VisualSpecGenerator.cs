using System.Text.Json;
using System.Text.Json.Serialization;
using Moba.Server.Content;

namespace Moba.Tools.AssetFactory;

/// <summary>
/// Distills an existing DSL entity + Style Bible + template into a buildable
/// visual generation spec. The spec is the only new artifact; it never replaces
/// the DSL and never contains gameplay truth.
/// </summary>
public static class VisualSpecGenerator
{
    public static Dictionary<string, object> Generate(ContentRegistry registry, ContentDefinition def)
    {
        return def.Type switch
        {
            "hero" => ForHero((HeroDefinition)def),
            "minion" => ForMinion((MinionDefinition)def),
            "tower" => ForTower((TowerDefinition)def),
            "item" => ForItem((ItemDefinition)def),
            "monster" => ForMonster((MonsterDefinition)def),
            "ability" => ForAbility((AbilityDefinition)def),
            "map" => ForMap((MapDefinition)def),
            _ => throw new ArgumentException($"no visual spec for type {def.Type}"),
        };
    }

    private static Dictionary<string, object> Base(string assetType, ContentDefinition def)
    {
        return new Dictionary<string, object>
        {
            ["assetType"] = assetType,
            ["assetId"] = def.Id,
            ["template"] = def switch
            {
                HeroDefinition h => h.VisualTemplateRef,
                _ => def.Type.ToUpperInvariant() + "_TEMPLATE_V1",
            },
            ["styleRef"] = StyleRefOf(def),
            ["contentVersion"] = def.ContentVersion,
            ["schemaVersion"] = def.SchemaVersion,
        };
    }

    private static string StyleRefOf(ContentDefinition def)
    {
        return def switch
        {
            HeroDefinition h => h.StyleRef,
            MinionDefinition m => m.StyleRef,
            TowerDefinition t => t.StyleRef,
            MonsterDefinition mo => mo.StyleRef,
            _ => "MOBA_FANTASY_V1",
        };
    }

    private static Dictionary<string, object> ForHero(HeroDefinition hero)
    {
        var role = hero.Role;
        var (weapon, headwear) = HeroStyle(role);
        var spec = Base("hero", hero);
        spec["faction"] = "blue";
        spec["visual"] = new Dictionary<string, object>
        {
            ["scaleStep"] = 1.0,
            ["role"] = role,
            ["weapon"] = weapon,
            ["headwear"] = headwear,
            ["stance"] = "A",
            ["bodyType"] = role switch
            {
                "tank" => "broad heavily armored",
                "assassin" => "lean agile",
                "marksman" => "slender ranged",
                "mage" => "slender robed caster",
                "fighter" => "muscular armored",
                _ => "balanced",
            },
            ["colors"] = new { primary = HeroPrimaryColor(role), secondary = "gold" },
        };
        return spec;
    }

    private static Dictionary<string, object> ForMinion(MinionDefinition minion)
    {
        var weapon = minion.MinionType switch
        {
            "melee" => "sword",
            "ranged" => "bow",
            "siege" => "mace",
            _ => "sword",
        };
        var spec = Base("minion", minion);
        spec["faction"] = "blue";
        spec["visual"] = new Dictionary<string, object>
        {
            ["scaleStep"] = 0.85,
            ["minionType"] = minion.MinionType,
            ["weapon"] = weapon,
        };
        return spec;
    }

    private static Dictionary<string, object> ForTower(TowerDefinition tower)
    {
        var spec = Base("tower", tower);
        spec["faction"] = "blue";
        spec["visual"] = new Dictionary<string, object>
        {
            ["tier"] = tower.TowerType,
            ["silhouette"] = tower.TowerType,
        };
        return spec;
    }

    private static Dictionary<string, object> ForItem(ItemDefinition item)
    {
        var spec = Base("item", item);
        spec["faction"] = "blue";
        spec["visual"] = new Dictionary<string, object>
        {
            ["category"] = item.Category,
            ["price"] = item.Price,
            ["rarity"] = item.Rarity ?? "common",
        };
        return spec;
    }

    private static Dictionary<string, object> ForMonster(MonsterDefinition monster)
    {
        var spec = Base("monster", monster);
        spec["faction"] = "neutral";
        spec["visual"] = new Dictionary<string, object>
        {
            ["campType"] = monster.CampType,
            ["role"] = "hostile",
        };
        return spec;
    }

    private static Dictionary<string, object> ForAbility(AbilityDefinition ability)
    {
        var spec = Base("ability", ability);
        spec["faction"] = "blue";
        var visual = new Dictionary<string, object>
        {
            ["targeting"] = ability.Targeting,
            ["radius"] = ability.Radius ?? 0.0,
            ["range"] = ability.Range ?? 0.0,
            ["effects"] = ability.Effects.Select(e => new Dictionary<string, object>
            {
                ["type"] = e.Type,
                ["damageType"] = e.DamageType ?? "magic",
            }).ToList<object>(),
        };
        spec["visual"] = visual;
        return spec;
    }

    private static Dictionary<string, object> ForMap(MapDefinition map)
    {
        var spec = Base("map", map);
        spec["faction"] = "neutral";
        var visual = new Dictionary<string, object>
        {
            ["mapSize"] = new Dictionary<string, object>
            {
                ["width"] = map.MapSize?.Width ?? 56.0,
                ["depth"] = map.MapSize?.Depth ?? 56.0,
            },
            ["lanePaths"] = map.Gameplay.TryGetValue("lanePaths", out var lanes)
                ? lanes.Cast<object>().ToList()
                : new List<object>(),
            ["towerSockets"] = map.Gameplay.TryGetValue("towerSockets", out var sockets)
                ? sockets.Cast<object>().ToList()
                : new List<object>(),
            ["spawnPoints"] = map.Gameplay.TryGetValue("spawnPoints", out var spawns)
                ? spawns.Cast<object>().ToList()
                : new List<object>(),
            ["jungleSpawns"] = map.Gameplay.TryGetValue("jungleSpawns", out var jungle)
                ? jungle.Cast<object>().ToList()
                : new List<object>(),
        };
        spec["visual"] = visual;
        return spec;
    }

    private static (string Weapon, string Headwear) HeroStyle(string role) => role switch
    {
        "tank" => ("mace", "helmet"),
        "assassin" => ("sword", "hood"),
        "marksman" => ("bow", "hood"),
        "mage" => ("staff", "hood"),
        "fighter" => ("sword", "helmet"),
        _ => ("sword", "hood"),
    };

    private static string HeroPrimaryColor(string role) => role switch
    {
        "tank" => "#3a5f9e",
        "assassin" => "#2e3a4a",
        "marksman" => "#3b6e52",
        "mage" => "#7a3b9e",
        "fighter" => "#9e5a3b",
        _ => "#3a7abf",
    };
}

public static class SpecSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(Dictionary<string, object> spec) =>
        JsonSerializer.Serialize(spec, Options);

    public static Dictionary<string, object>? Deserialize(ReadOnlySpan<char> text) =>
        JsonSerializer.Deserialize<Dictionary<string, object>>(text, Options);
}