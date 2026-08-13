using Moba.Server.Content;

namespace Moba.Tools;

public sealed record AssetIssue(string AssetId, string Kind, string Message);

public sealed record AssetBudget(string Type, int TargetTriangles, int HardMaxTriangles, int TexturePreferred, int TextureMax);

public sealed class AssetValidator
{
    public string AssetsRoot { get; }
    public ContentRegistry Content { get; }

    public AssetValidator(ContentRegistry content, string assetsRoot)
    {
        Content = content;
        AssetsRoot = assetsRoot;
    }

    public IReadOnlyList<AssetIssue> ValidateAll()
    {
        var issues = new List<AssetIssue>();
        foreach (var hero in Content.Heroes.Values)
        {
            ValidateAsset(issues, hero.Id, "hero", hero.Assets.ToDictionary(a => a.Key, a => (string?)a.Value), AssetBudgets.Hero);
        }
        foreach (var minion in Content.Minions.Values)
        {
            ValidateAsset(issues, minion.Id, "minion", minion.Assets.ToDictionary(a => a.Key, a => (string?)a.Value), AssetBudgets.Minion);
        }
        foreach (var tower in Content.Towers.Values)
        {
            ValidateAsset(issues, tower.Id, "tower", tower.Assets.ToDictionary(a => a.Key, a => (string?)a.Value), AssetBudgets.Tower);
        }
        foreach (var item in Content.Items.Values)
        {
            ValidateAsset(issues, item.Id, "item", item.Assets, AssetBudgets.Item);
        }
        return issues;
    }

    private void ValidateAsset(List<AssetIssue> issues, string id, string type, IReadOnlyDictionary<string, string?> assets, AssetBudget budget)
    {
        var modelRequired = type != "item";
        if (!assets.TryGetValue("model", out var modelRaw) || string.IsNullOrEmpty(modelRaw))
        {
            if (modelRequired)
            {
                issues.Add(new AssetIssue(id, "asset.model", $"{type} '{id}' has no model reference"));
            }
            return;
        }

        var model = modelRaw;
        var rel = model.TrimStart('/');
        if (!rel.StartsWith("assets/", StringComparison.Ordinal))
        {
            issues.Add(new AssetIssue(id, "asset.model.path", $"{type} '{id}' model path should start with 'assets/': {model}"));
        }
        if (!rel.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new AssetIssue(id, "asset.model.format", $"{type} '{id}' model must be GLB: {model}"));
        }

        var parts = rel.Split('/');
        foreach (var part in parts)
        {
            if (part != part.ToLowerInvariant() || part.Any(char.IsWhiteSpace))
            {
                issues.Add(new AssetIssue(id, "asset.model.naming", $"{type} '{id}' path must be lowercase_snake_case: {model}"));
                break;
            }
        }

        var full = Path.Combine(AssetsRoot, rel.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full))
        {
            issues.Add(new AssetIssue(id, "asset.model.missing", $"{type} '{id}' references missing GLB: {model}"));
        }
    }

    public IReadOnlyList<AssetIssue> ValidateBudget(string glbPath, string type)
    {
        var issues = new List<AssetIssue>();
        var budget = type switch
        {
            "hero" => AssetBudgets.Hero,
            "minion" => AssetBudgets.Minion,
            "tower" => AssetBudgets.Tower,
            "item" => AssetBudgets.Item,
            _ => null,
        };
        if (budget is null)
        {
            issues.Add(new AssetIssue(Path.GetFileName(glbPath), "budget.type", $"Unknown budget type '{type}'"));
            return issues;
        }

        if (!File.Exists(glbPath))
        {
            issues.Add(new AssetIssue(Path.GetFileName(glbPath), "budget.missing", $"GLB not found: {glbPath}"));
            return issues;
        }

        var triangles = ReadTriangleCount(glbPath);
        if (triangles > budget.HardMaxTriangles)
        {
            issues.Add(new AssetIssue(Path.GetFileName(glbPath), "budget.triangles", $"triangles {triangles} exceed hard max {budget.HardMaxTriangles}"));
        }
        return issues;
    }

    public static long ReadTriangleCount(string glbPath)
    {
        var bytes = File.ReadAllBytes(glbPath);
        if (bytes.Length < 20) return 0;
        var jsonLen = BitConverter.ToInt32(bytes, 12);
        var jsonStart = 12 + 8;
        if (jsonStart + jsonLen > bytes.Length) return 0;
        var json = bytes.AsMemory(jsonStart, jsonLen);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var meshes = doc.RootElement.TryGetProperty("meshes", out var m) ? m : default;
        long total = 0;
        if (meshes.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var mesh in meshes.EnumerateArray())
            {
                if (mesh.TryGetProperty("primitives", out var prims) && prims.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    foreach (var prim in prims.EnumerateArray())
                    {
                        if (prim.TryGetProperty("indices", out var idx) && idx.TryGetInt32(out var count))
                        {
                            total += count / 3;
                        }
                    }
                }
            }
        }
        return total;
    }
}

public static class AssetBudgets
{
    public static readonly AssetBudget Hero = new("hero", 25000, 40000, 1024, 2048);
    public static readonly AssetBudget Minion = new("minion", 8000, 14000, 1024, 1024);
    public static readonly AssetBudget Tower = new("tower", 12000, 22000, 1024, 1024);
    public static readonly AssetBudget Item = new("item", 3000, 6000, 512, 1024);
}
