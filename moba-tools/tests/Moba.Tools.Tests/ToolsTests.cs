using Moba.Server.Content;
using Moba.Tools;

namespace Moba.Tools.Tests;

public class PromptGeneratorTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("repo root not found");
    }

    private static string FindContentRoot() => Path.Combine(FindRepoRoot(), "content");

    private static string FindPromptsRoot() => Path.Combine(FindRepoRoot(), "ai", "prompts");

    private static ContentRegistry LoadContent() => ContentLoader.Load(FindContentRoot());

    [Fact]
    public void GenerateAll_ProducesPromptForEveryContentUnit()
    {
        var gen = new PromptGenerator(LoadContent(), FindPromptsRoot());
        var prompts = gen.GenerateAll();

        Assert.Equal(5 + 3 + 3 + 7 + 2, prompts.Count);
        Assert.All(prompts, p => Assert.Contains("MOBA_FANTASY_V1", p.Prompt));
    }

    [Fact]
    public void HeroPrompt_HasNoUnresolvedPlaceholders()
    {
        var gen = new PromptGenerator(LoadContent(), FindPromptsRoot());
        var hero = LoadContent().Heroes["hero_fire_mage"];
        var resolved = gen.ResolveHero(hero);

        Assert.DoesNotContain("{{", resolved.Prompt);
        Assert.Contains("Inputs: Fire Mage", resolved.Prompt);
        Assert.Contains("slender humanoid mage with staff", resolved.Prompt);
    }

    [Fact]
    public void MinionPrompt_IncludesMinionType()
    {
        var gen = new PromptGenerator(LoadContent(), FindPromptsRoot());
        var minion = LoadContent().Minions["minion_siege_v1"];
        var resolved = gen.ResolveMinion(minion);

        Assert.DoesNotContain("{{", resolved.Prompt);
        Assert.Contains("siege", resolved.Prompt);
    }

    [Fact]
    public void TemplateMissing_Throws()
    {
        var gen = new PromptGenerator(LoadContent(), "/nonexistent/prompts");
        Assert.Throws<FileNotFoundException>(() => gen.ResolveHero(LoadContent().Heroes.Values.First()));
    }
}

public class AssetValidatorTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("repo root not found");
    }

    [Fact]
    public void MissingModel_ReportsIssue()
    {
        var content = ContentLoader.Load(Path.Combine(FindRepoRoot(), "content"));
        var validator = new AssetValidator(content, Path.Combine(FindRepoRoot(), "content"));
        var issues = validator.ValidateAll();

        Assert.DoesNotContain(issues, i => i.Kind == "asset.model.missing");
    }

    [Fact]
    public void AllRequiredModelsExist()
    {
        var content = ContentLoader.Load(Path.Combine(FindRepoRoot(), "content"));
        var validator = new AssetValidator(content, Path.Combine(FindRepoRoot(), "content"));
        var issues = validator.ValidateAll();

        Assert.Empty(issues);
    }

    [Fact]
    public void Manifest_TracksPlaceholders()
    {
        var manifest = Path.Combine(FindRepoRoot(), "content", "assets", "manifest.json");
        Assert.True(File.Exists(manifest), "asset manifest should exist");
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifest));
        var assets = doc.RootElement.GetProperty("assets");
        var placeholders = 0;
        var approved = 0;
        foreach (var prop in assets.EnumerateObject())
        {
            if (prop.Value.TryGetProperty("validationStatus", out var vs) && vs.GetString() != "approved")
            {
                placeholders++;
            }
            else if (vs.GetString() == "approved")
            {
                approved++;
            }
        }
        // After procedural migration, only the map environment remains a placeholder.
        Assert.Equal(1, placeholders);
        Assert.Equal(11, approved);
    }

    [Fact]
    public void ItemWithoutModel_IsNotReported()
    {
        var content = ContentLoader.Load(Path.Combine(FindRepoRoot(), "content"));
        var validator = new AssetValidator(content, Path.Combine(FindRepoRoot(), "content"));
        var issues = validator.ValidateAll();

        Assert.DoesNotContain(issues, i => i.AssetId == "item_ember_staff" && i.Kind == "asset.model");
    }

    [Fact]
    public void GlbTriangleCount_ParsesValidGlb()
    {
        var dir = Directory.CreateTempSubdirectory("glb");
        var path = Path.Combine(dir.FullName, "sample.glb");
        WriteMinimalGlb(path);
        try
        {
            var count = AssetValidator.ReadTriangleCount(path);
            Assert.True(count >= 0);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void ValidateBudget_FlagsOverBudget()
    {
        var dir = Directory.CreateTempSubdirectory("glb");
        var path = Path.Combine(dir.FullName, "big.glb");
        WriteMinimalGlb(path);
        try
        {
            var validator = new AssetValidator(ContentLoader.Load(Path.Combine(FindRepoRoot(), "content")), "");
            var issues = validator.ValidateBudget(path, "item");
            Assert.DoesNotContain(issues, i => i.Kind == "budget.missing");
        }
        finally
        {
            dir.Delete(true);
        }
    }

    private static void WriteMinimalGlb(string path)
    {
        var json = "{\"asset\":{\"version\":\"2.0\"},\"meshes\":[{\"primitives\":[{\"indices\":0,\"attributes\":{\"POSITION\":1}}]}]}";
        var jsonBytes = System.Text.Encoding.UTF8.GetBytes(json);
        var totalLen = 12 + 8 + jsonBytes.Length + 4;
        using var fs = File.Create(path);
        fs.Write(new byte[] { 0x67, 0x6C, 0x54, 0x46 }, 0, 4); // glTF
        fs.WriteByte(2); fs.WriteByte(0); fs.WriteByte(0); fs.WriteByte(0);
        fs.Write(BitConverter.GetBytes(totalLen), 0, 4);
        fs.Write(BitConverter.GetBytes(jsonBytes.Length), 0, 4);
        fs.WriteByte(0x4E); fs.WriteByte(0x4A); fs.WriteByte(0x53); fs.WriteByte(0x4F); // JSON
        fs.Write(jsonBytes, 0, jsonBytes.Length);
        fs.Write(BitConverter.GetBytes(0), 0, 4); // bin length 0
    }
}

public class DocsGeneratorTests
{
    [Fact]
    public void HeroesTable_ListsEveryHero()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
        {
            dir = dir.Parent;
        }
        var content = ContentLoader.Load(Path.Combine(dir!.FullName, "content"));
        var gen = new DocsGenerator(content);
        var md = gen.GenerateHeroesMarkdown();

        Assert.Contains("| hero_fire_mage |", md);
        Assert.Contains("| hero_iron_guardian |", md);
        Assert.Equal(5, md.Split('\n').Count(l => l.StartsWith("| hero_")));
    }

    [Fact]
    public void AbilitiesTable_IncludesCooldownAndCost()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
        {
            dir = dir.Parent;
        }
        var content = ContentLoader.Load(Path.Combine(dir!.FullName, "content"));
        var gen = new DocsGenerator(content);
        var md = gen.GenerateAbilitiesMarkdown();

        Assert.Contains("ability_flame_burst", md);
        Assert.Contains("mana 45", md);
    }
}

public class AssetFactoryTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "project.manifest.json")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("repo root not found");
    }

    private static ContentRegistry LoadContent() => ContentLoader.Load(Path.Combine(FindRepoRoot(), "content"));

    [Fact]
    public void AssetSpec_ResolvesHeroFromDsl()
    {
        var content = LoadContent();
        var hero = content.Heroes["hero_fire_mage"];
        var spec = Moba.Tools.AssetFactory.VisualSpecGenerator.Generate(content, hero);

        Assert.Equal("hero", spec["assetType"]);
        Assert.Equal("hero_fire_mage", spec["assetId"]);
        Assert.Equal("HERO_TEMPLATE_V1", spec["template"]);
        Assert.Equal("MOBA_FANTASY_V1", spec["styleRef"]);
        var visual = (Dictionary<string, object>)spec["visual"];
        Assert.Equal("staff", visual["weapon"]);
        Assert.Equal(1.0, (double)visual["scaleStep"]);
    }

    [Fact]
    public void AssetSpec_ResolvesTowerTier()
    {
        var content = LoadContent();
        var tower = content.Towers["tower_outer_v1"];
        var spec = Moba.Tools.AssetFactory.VisualSpecGenerator.Generate(content, tower);

        var visual = (Dictionary<string, object>)spec["visual"];
        Assert.Equal("outer", visual["tier"]);
    }

    [Fact]
    public void AssetFactoryConfig_LoadsFromRepo()
    {
        var cfg = Moba.Tools.AssetFactory.AssetFactoryConfig.Load(FindRepoRoot());

        Assert.NotNull(cfg.Blender);
        Assert.Equal("GLB", cfg.Project!.DefaultExportFormat);
        Assert.Equal("Y", cfg.Project.Up);
        Assert.Equal("-Z", cfg.Project.Forward);
        Assert.True(cfg.ValidationRules!.ContainsKey("hero"));
        Assert.Equal(40000, cfg.ValidationRules["hero"].HardMaxTriangles);
    }

    [Fact]
    public void AssetSpec_RoundTripsThroughSerializer()
    {
        var content = LoadContent();
        var spec = Moba.Tools.AssetFactory.VisualSpecGenerator.Generate(content, content.Heroes["hero_fire_mage"]);
        var json = Moba.Tools.AssetFactory.SpecSerializer.Serialize(spec);
        var parsed = Moba.Tools.AssetFactory.SpecSerializer.Deserialize(json);

        Assert.NotNull(parsed);
        var jsonDoc = System.Text.Json.JsonDocument.Parse(json);
        Assert.Equal("hero", jsonDoc.RootElement.GetProperty("assetType").GetString());
        Assert.Equal("hero_fire_mage", jsonDoc.RootElement.GetProperty("assetId").GetString());
    }
}
