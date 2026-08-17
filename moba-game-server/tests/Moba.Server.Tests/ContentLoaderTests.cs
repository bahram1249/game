using Moba.Server.Content;

namespace Moba.Server.Tests;

public class ContentLoaderTests
{
    private static string FindContentRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "content", "style", "STYLE_BIBLE_V1.json");
            if (File.Exists(candidate))
            {
                return Path.GetDirectoryName(Path.GetDirectoryName(candidate))!;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("content root not found");
    }

    [Fact]
    public void Load_SampleContent_RegistersAllTypes()
    {
        var registry = ContentLoader.Load(FindContentRoot());

        Assert.Equal(5, registry.Heroes.Count);
        Assert.Equal(20, registry.Abilities.Count);
        Assert.Equal(7, registry.Items.Count);
        Assert.Equal(3, registry.Minions.Count);
        Assert.Equal(3, registry.Towers.Count);
        Assert.Equal(2, registry.Maps.Count);
        Assert.Single(registry.Styles);
        Assert.Single(registry.Waves);
    }

    [Fact]
    public void Load_HeroFireMage_HasFourAbilities()
    {
        var registry = ContentLoader.Load(FindContentRoot());

        var hero = registry.Heroes["hero_fire_mage"];
        Assert.Equal(4, hero.Abilities.Count);
        Assert.Equal("mage", hero.Role);
        Assert.Equal("MOBA_FANTASY_V1", hero.StyleRef);
    }

    [Fact]
    public void Load_Map_HasLanePathsAndWaveRefs()
    {
        var registry = ContentLoader.Load(FindContentRoot());

        var map = registry.Maps["map_classic_3_lane"];
        Assert.Equal(3, map.Lanes.Count);
        Assert.True(map.Gameplay.ContainsKey("lanePaths"));
        Assert.Equal(3, map.Gameplay["lanePaths"].Count);
        Assert.Contains("wave_classic_v1", map.Gameplay["waveRefs"]);
    }

    [Fact]
    public void Load_Wave_CompositionReferencesMinions()
    {
        var registry = ContentLoader.Load(FindContentRoot());

        var wave = registry.Waves["wave_classic_v1"];
        Assert.Equal(15.0, wave.FirstSpawnTime);
        Assert.Equal(30.0, wave.Interval);
        Assert.Equal(3, wave.Lanes.Count);
        foreach (var lane in wave.Lanes)
        {
            foreach (var minionId in lane.Composition)
            {
                Assert.Contains(minionId, registry.Minions.Keys);
            }
        }
    }

    [Fact]
    public void Validate_SampleContent_HasNoIssues()
    {
        var registry = ContentLoader.Load(FindContentRoot());
        var issues = ContentValidator.Validate(registry);

        Assert.Empty(issues);
    }

    [Fact]
    public void Validate_MissingAbilityReference_ProducesIssue()
    {
        var registry = ContentLoader.Load(FindContentRoot());
        registry.AddHero(new HeroDefinition
        {
            Id = "hero_broken",
            Type = "hero",
            StyleRef = "MOBA_FANTASY_V1",
            VisualTemplateRef = "HERO_TEMPLATE_V1",
            Role = "fighter",
            Stats = new Dictionary<string, double> { ["health"] = 500 },
            Abilities = new[] { "ability_nonexistent", "x", "y", "z" },
            Assets = new Dictionary<string, string> { ["model"] = "m", ["icon"] = "i" },
        });

        var issues = ContentValidator.Validate(registry);

        var abilityIssues = Assert.Single(issues, i => i.Message.Contains("ability_nonexistent"));
        Assert.Equal("hero_broken", abilityIssues.Id);
    }

    [Fact]
    public void Validate_NotFourAbilities_ProducesIssue()
    {
        var registry = ContentLoader.Load(FindContentRoot());
        registry.AddHero(new HeroDefinition
        {
            Id = "hero_one_ability",
            Type = "hero",
            StyleRef = "MOBA_FANTASY_V1",
            VisualTemplateRef = "HERO_TEMPLATE_V1",
            Role = "support",
            Stats = new Dictionary<string, double>(),
            Abilities = new[] { "ability_flame_burst" },
            Assets = new Dictionary<string, string> { ["model"] = "m", ["icon"] = "i" },
        });

        var issues = ContentValidator.Validate(registry);

        Assert.Contains(issues, i => i.Kind == "hero.abilities" && i.Id == "hero_one_ability");
    }

    [Fact]
    public void Validate_MalformedMapPositions_ProducesIssues()
    {
        var registry = ContentLoader.Load(FindContentRoot());
        registry.AddMap(new MapDefinition
        {
            Id = "map_bad",
            Type = "map",
            StyleRef = "MOBA_FANTASY_V1",
            Lanes = new[] { "top", "mid", "bottom" },
            Gameplay = new Dictionary<string, IReadOnlyList<string>>
            {
                ["spawnPoints"] = new[] { "badspawn", "team_red_base:24,24" },
                ["towerSockets"] = new[] { "broken" },
                ["lanePaths"] = new[] { "top:0,0|1,1" },
                ["walkableAreas"] = Array.Empty<string>(),
                ["visionZones"] = Array.Empty<string>(),
                ["jungleSpawns"] = new[] { "camp_missing:x:-8,-8:blue" },
            },
            Assets = new Dictionary<string, string> { ["environment"] = "e.glb" },
            HeroSpawnPoints = new Dictionary<string, string> { ["2"] = "notnum" },
        });

        var issues = ContentValidator.Validate(registry);

        Assert.Contains(issues, i => i.Kind == "map.spawnPoints" && i.Id == "map_bad");
        Assert.Contains(issues, i => i.Kind == "map.heroSpawnPoints" && i.Id == "map_bad");
        Assert.Contains(issues, i => i.Kind == "map.towerSockets" && i.Id == "map_bad");
        Assert.Contains(issues, i => i.Kind == "map.jungleSpawns" && i.Id == "map_bad");
    }
}
