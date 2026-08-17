using System.Text.Json;

namespace Moba.Tools.AssetFactory;

public sealed record BlenderConfig(string Version, string Executable, string MinimumVersion, string InstallMethod);

public sealed record ProjectConfig(
    double UnitScaleMeters,
    string Up,
    string Forward,
    string DefaultExportFormat,
    string AssetRoot,
    string GeneratedAssetRoot,
    string PreviewRoot,
    string GenerationRoot);

public sealed record ValidationRule(string AssetType, int HardMaxTriangles, int TargetTriangles);

public sealed class AssetFactoryConfig
{
    public BlenderConfig? Blender { get; init; }
    public ProjectConfig? Project { get; init; }
    public string? StyleBibleReference { get; init; }
    public Dictionary<string, ValidationRule>? ValidationRules { get; init; }

    public static AssetFactoryConfig Load(string repoRoot)
    {
        var path = Path.Combine(repoRoot, "moba-asset-factory", "config.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;

        var blender = root.GetProperty("blender");
        var project = root.GetProperty("project");
        var coords = project.GetProperty("coordinateSystem");
        var rules = root.GetProperty("validationRules").GetProperty("maxTriangles");
        var targets = root.GetProperty("validationRules").GetProperty("targetTriangles");

        var parsedRules = new Dictionary<string, ValidationRule>();
        foreach (var prop in rules.EnumerateObject())
        {
            var target = targets.TryGetProperty(prop.Name, out var t) ? t.GetInt32() : prop.Value.GetInt32();
            parsedRules[prop.Name] = new ValidationRule(prop.Name, prop.Value.GetInt32(), target);
        }

        return new AssetFactoryConfig
        {
            Blender = new BlenderConfig(
                blender.GetProperty("version").GetString() ?? "5.2.0",
                blender.GetProperty("executable").GetString() ?? "blender",
                blender.GetProperty("minimumVersion").GetString() ?? "3.6.0",
                blender.GetProperty("installMethod").GetString() ?? "brew"),
            Project = new ProjectConfig(
                project.GetProperty("unitScaleMeters").GetDouble(),
                coords.GetProperty("up").GetString() ?? "Y",
                coords.GetProperty("forward").GetString() ?? "-Z",
                project.GetProperty("defaultExportFormat").GetString() ?? "GLB",
                project.GetProperty("assetRoot").GetString() ?? "content/assets",
                project.GetProperty("generatedAssetRoot").GetString() ?? "moba-asset-factory/output",
                project.GetProperty("previewRoot").GetString() ?? "moba-asset-factory/output/preview",
                project.GetProperty("generationRoot").GetString() ?? "moba-asset-factory/generated"),
            StyleBibleReference = root.GetProperty("styleBibleReference").GetString(),
            ValidationRules = parsedRules,
        };
    }

    public ValidationRule? RuleFor(string assetType) =>
        ValidationRules is not null && ValidationRules.TryGetValue(assetType, out var r) ? r : null;
}