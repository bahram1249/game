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

        Assert.Single(registry.Heroes);
        Assert.Equal(4, registry.Abilities.Count);
        Assert.Single(registry.Items);
        Assert.Single(registry.Minions);
        Assert.Single(registry.Towers);
        Assert.Single(registry.Maps);
        Assert.Single(registry.Styles);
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
}
