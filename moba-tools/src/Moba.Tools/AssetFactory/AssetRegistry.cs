using System.Text.Json;
using System.Text.Json.Nodes;

namespace Moba.Tools.AssetFactory;

/// <summary>
/// Lifecycle metadata for generated assets. Stable identity independent of the
/// GLB filename. Lives in moba-asset-factory/registry/manifest.json so it does
/// not disturb the runtime content/assets/manifest.json (source of runtime truth).
/// </summary>
public sealed class AssetRegistry
{
    private readonly string _path;
    private JsonObject _root;

    public AssetRegistry(string path)
    {
        _path = path;
        _root = File.Exists(path)
            ? JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? new JsonObject()
            : new JsonObject();
        _root["assets"] ??= new JsonObject();
    }

    public JsonObject Assets => _root["assets"]!.AsObject();

    public static AssetRegistry Load(string repoRoot)
    {
        return new AssetRegistry(Path.Combine(repoRoot, "moba-asset-factory", "registry", "manifest.json"));
    }

    public void Record(
        string assetId,
        string assetType,
        string template,
        string styleRef,
        int contentVersion,
        string sourceDslPath,
        string specPath,
        string glbPath,
        string? previewPath,
        string generatorVersion,
        string blenderVersion,
        string status,
        int? triangles,
        bool validated)
    {
        var now = DateTimeOffset.UtcNow.ToString("o");
        var createdAt = now;
        var history = new JsonArray();

        // Preserve identity + history from a previous entry, but build fresh nodes.
        if (Assets[assetId] is JsonObject existing)
        {
            createdAt = existing["createdAt"]?.GetValue<string>() ?? now;
            if (existing["history"] is JsonArray prev)
            {
                foreach (var h in prev)
                {
                    history.Add(h?.DeepClone());
                }
            }
        }

        history.Add(new JsonObject
        {
            ["at"] = now,
            ["contentVersion"] = contentVersion,
            ["status"] = status,
            ["validated"] = validated,
        });

        Assets[assetId] = new JsonObject
        {
            ["assetId"] = assetId,
            ["assetType"] = assetType,
            ["templateRef"] = template,
            ["styleRef"] = styleRef,
            ["contentVersion"] = contentVersion,
            ["sourceDslPath"] = sourceDslPath,
            ["generationSpecPath"] = specPath,
            ["glbPath"] = glbPath,
            ["previewPath"] = previewPath,
            ["generatorVersion"] = generatorVersion,
            ["blenderVersion"] = blenderVersion,
            ["generationStatus"] = status,
            ["validationStatus"] = validated ? "approved" : "needs_work",
            ["triangles"] = triangles,
            ["createdAt"] = createdAt,
            ["updatedAt"] = now,
            ["history"] = history,
        };
        Save();
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(_path);
        if (dir is not null) Directory.CreateDirectory(dir);
        File.WriteAllText(_path, _root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    public string ListSummary()
    {
        var lines = new List<string>();
        foreach (var (id, node) in Assets)
        {
            if (node is not JsonObject o) continue;
            lines.Add($"{id,-40} type={o["assetType"]} status={o["generationStatus"]} validated={o["validationStatus"]} v{o["contentVersion"]}");
        }
        return string.Join("\n", lines);
    }

    public int Count => Assets.Count;
}