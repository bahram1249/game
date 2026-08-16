using System.Text.Json;
using System.Text.Json.Serialization;

namespace Moba.Server.Content;

public sealed class ContentRegistry
{
    public IReadOnlyDictionary<string, HeroDefinition> Heroes => _heroes;
    public IReadOnlyDictionary<string, AbilityDefinition> Abilities => _abilities;
    public IReadOnlyDictionary<string, ItemDefinition> Items => _items;
    public IReadOnlyDictionary<string, MinionDefinition> Minions => _minions;
    public IReadOnlyDictionary<string, MonsterDefinition> Monsters => _monsters;
    public IReadOnlyDictionary<string, JungleCampDefinition> JungleCamps => _jungleCamps;
    public IReadOnlyDictionary<string, TowerDefinition> Towers => _towers;
    public IReadOnlyDictionary<string, MapDefinition> Maps => _maps;
    public IReadOnlyDictionary<string, StyleDefinition> Styles => _styles;
    public IReadOnlyDictionary<string, WaveDefinition> Waves => _waves;

    private readonly Dictionary<string, HeroDefinition> _heroes = new();
    private readonly Dictionary<string, AbilityDefinition> _abilities = new();
    private readonly Dictionary<string, ItemDefinition> _items = new();
    private readonly Dictionary<string, MinionDefinition> _minions = new();
    private readonly Dictionary<string, MonsterDefinition> _monsters = new();
    private readonly Dictionary<string, JungleCampDefinition> _jungleCamps = new();
    private readonly Dictionary<string, TowerDefinition> _towers = new();
    private readonly Dictionary<string, MapDefinition> _maps = new();
    private readonly Dictionary<string, StyleDefinition> _styles = new();
    private readonly Dictionary<string, WaveDefinition> _waves = new();

    public void AddHero(HeroDefinition def) => _heroes[def.Id] = def;
    public void AddAbility(AbilityDefinition def) => _abilities[def.Id] = def;
    public void AddItem(ItemDefinition def) => _items[def.Id] = def;
    public void AddMinion(MinionDefinition def) => _minions[def.Id] = def;
    public void AddMonster(MonsterDefinition def) => _monsters[def.Id] = def;
    public void AddJungleCamp(JungleCampDefinition def) => _jungleCamps[def.Id] = def;
    public void AddTower(TowerDefinition def) => _towers[def.Id] = def;
    public void AddMap(MapDefinition def) => _maps[def.Id] = def;
    public void AddStyle(StyleDefinition def) => _styles[def.Id] = def;
    public void AddWave(WaveDefinition def) => _waves[def.Id] = def;

    public int TotalCount => _heroes.Count + _abilities.Count + _items.Count + _minions.Count + _monsters.Count + _jungleCamps.Count + _towers.Count + _maps.Count + _styles.Count + _waves.Count;
}

public static class ContentLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    };

    public static ContentRegistry Load(string contentRoot)
    {
        var registry = new ContentRegistry();
        if (!Directory.Exists(contentRoot))
        {
            throw new DirectoryNotFoundException($"Content root not found: {contentRoot}");
        }

        foreach (var file in Directory.EnumerateFiles(contentRoot, "*.json", SearchOption.AllDirectories))
        {
            if (file.Contains(".schema", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var json = File.ReadAllText(file);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var type = root.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : null;
            switch (type)
            {
                case "hero":
                    registry.AddHero(root.Deserialize<HeroDefinition>(Options)!);
                    break;
                case "ability":
                    registry.AddAbility(root.Deserialize<AbilityDefinition>(Options)!);
                    break;
                case "item":
                    registry.AddItem(root.Deserialize<ItemDefinition>(Options)!);
                    break;
                case "minion":
                    registry.AddMinion(root.Deserialize<MinionDefinition>(Options)!);
                    break;
                case "monster":
                    registry.AddMonster(root.Deserialize<MonsterDefinition>(Options)!);
                    break;
                case "jungle_camp":
                    registry.AddJungleCamp(root.Deserialize<JungleCampDefinition>(Options)!);
                    break;
                case "tower":
                    registry.AddTower(root.Deserialize<TowerDefinition>(Options)!);
                    break;
                case "map":
                    registry.AddMap(root.Deserialize<MapDefinition>(Options)!);
                    break;
                case "wave":
                    registry.AddWave(root.Deserialize<WaveDefinition>(Options)!);
                    break;
                case null:
                    if (root.TryGetProperty("id", out _) && root.TryGetProperty("version", out _))
                    {
                        registry.AddStyle(root.Deserialize<StyleDefinition>(Options)!);
                    }
                    break;
            }
        }

        return registry;
    }
}
