using Moba.Server.Content;

namespace Moba.Tools.AssetFactory;

/// <summary>
/// `moba asset` command implementations.
///   blender setup|check   bootstrap Blender
///   spec <type> <id>      ensure/print visual generation spec for a DSL entity
///   generate <type> <id>  run Blender headless to produce GLB + preview + report
///   validate <type> <id>  inspect the last report / re-run generation check
///   history <type> <id>   show lifecycle history
///   list                  list registered generated assets + placeholders
/// </summary>
public static class AssetFactoryCommands
{
    private static ContentDefinition? FindById(ContentRegistry registry, string type, string id)
    {
        return type switch
        {
            "hero" => registry.Heroes.GetValueOrDefault(id),
            "minion" => registry.Minions.GetValueOrDefault(id),
            "tower" => registry.Towers.GetValueOrDefault(id),
            "item" => registry.Items.GetValueOrDefault(id),
            "monster" => registry.Monsters.GetValueOrDefault(id),
            "ability" => registry.Abilities.GetValueOrDefault(id),
            "map" => registry.Maps.GetValueOrDefault(id),
            _ => null,
        };
    }

    private static ContentDefinition? FindByAssetId(ContentRegistry registry, string type, string id)
    {
        var def = FindById(registry, type, id);
        if (def is not null) return def;
        // accept prefixed ids "hero_fire_mage" -> type "hero"
        foreach (var (t, map) in new (string, System.Collections.Generic.IEnumerable<ContentDefinition>)[]
        {
            ("hero", registry.Heroes.Values),
            ("minion", registry.Minions.Values),
            ("tower", registry.Towers.Values),
            ("item", registry.Items.Values),
            ("monster", registry.Monsters.Values),
            ("ability", registry.Abilities.Values),
        })
        {
            if (type != "*" && type != t) continue;
            var hit = map.FirstOrDefault(d => d.Id == id);
            if (hit is not null) return hit;
        }
        return null;
    }

    public static int Run(string[] args, ContentRegistry registry, string repoRoot)
    {
        if (args.Length < 2)
        {
            PrintUsage();
            return 1;
        }
        var sub = args[1].ToLowerInvariant();
        var cfg = AssetFactoryConfig.Load(repoRoot);

        switch (sub)
        {
            case "blender":
                return RunBlender(cfg, repoRoot, args.Skip(2).ToArray());
            case "spec":
                return RunSpec(cfg, registry, repoRoot, GetEntityArgs(args));
            case "generate":
                return RunGenerate(cfg, registry, repoRoot, GetEntityArgs(args));
            case "validate":
                return RunValidate(cfg, registry, repoRoot, GetEntityArgs(args));
            case "history":
                return RunHistory(repoRoot, GetEntityArgs(args));
            case "list":
                return RunList(repoRoot, registry);
            default:
                PrintUsage();
                return 1;
        }
    }

    private static string[] GetEntityArgs(string[] args) => args.Skip(2).ToArray();

    private static int RunBlender(AssetFactoryConfig cfg, string repoRoot, string[] args)
    {
        var action = args.Length > 0 ? args[0].ToLowerInvariant() : "check";
        var script = Path.Combine(repoRoot, "moba-asset-factory", "bootstrap", "blender_bootstrap.py");
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "python3",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(script);
        psi.ArgumentList.Add(action);

        using var proc = System.Diagnostics.Process.Start(psi) ?? throw new InvalidOperationException("failed to start python3");
        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        Console.Write(stdout);
        if (!string.IsNullOrWhiteSpace(stderr)) Console.Error.Write(stderr);
        return proc.ExitCode;
    }

    private static int RunSpec(AssetFactoryConfig cfg, ContentRegistry registry, string repoRoot, string[] args)
    {
        if (args.Length < 2) return Error("usage: moba asset spec <type> <id>");
        var type = args[0].ToLowerInvariant();
        var id = args[1].ToLowerInvariant();
        var def = FindByAssetId(registry, type, id);
        if (def is null) return Error($"no DSL entity {type}:{id}");

        var spec = VisualSpecGenerator.Generate(registry, def);
        var rel = Path.Combine("specs", def.Type, $"{def.Id}.spec.json");
        var abs = Path.Combine(repoRoot, "moba-asset-factory", rel);
        Directory.CreateDirectory(Path.GetDirectoryName(abs)!);

        if (args.Contains("--print"))
        {
            Console.WriteLine(SpecSerializer.Serialize(spec));
            return 0;
        }

        if (!File.Exists(abs))
        {
            File.WriteAllText(abs, SpecSerializer.Serialize(spec) + "\n");
            Console.WriteLine($"wrote {rel}");
        }
        else
        {
            Console.WriteLine($"exists {rel} (unchanged; edit the spec to override)");
        }
        return 0;
    }

    private static int RunGenerate(AssetFactoryConfig cfg, ContentRegistry registry, string repoRoot, string[] args)
    {
        if (args.Length < 2) return Error("usage: moba asset generate <type> <id>");
        var type = args[0].ToLowerInvariant();
        var id = args[1].ToLowerInvariant();
        var def = FindByAssetId(registry, type, id);
        if (def is null) return Error($"no DSL entity {type}:{id}");

        // ensure generation spec exists
        var specRel = Path.Combine("specs", def.Type, $"{def.Id}.spec.json");
        var specAbs = Path.Combine(repoRoot, "moba-asset-factory", specRel);
        if (!File.Exists(specAbs))
        {
            File.WriteAllText(specAbs, SpecSerializer.Serialize(VisualSpecGenerator.Generate(registry, def)) + "\n");
            Console.WriteLine($"wrote {specRel}");
        }

        // The spec is the editable regeneration source: if it carries a newer
        // contentVersion (user bumped it), that drives versioning; otherwise use
        // the DSL contentVersion. --version N forces a specific version.
        var specVersion = def.ContentVersion;
        if (args.Contains("--version"))
        {
            var idx = Array.IndexOf(args, "--version");
            if (idx + 1 < args.Length && int.TryParse(args[idx + 1], out var forced))
            {
                specVersion = forced;
            }
        }
        else
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(specAbs));
                if (doc.RootElement.TryGetProperty("contentVersion", out var v)) specVersion = v.GetInt32();
            }
            catch
            {
                // fall back to DSL version
            }
        }

        var outDir = Path.Combine(repoRoot, cfg.Project!.GeneratedAssetRoot, def.Type, def.Id);
        Directory.CreateDirectory(outDir);

        Console.WriteLine($"[asset] generating {def.Type}:{def.Id} with Blender {cfg.Blender?.Version}");
        var result = BlenderRunner.Run(cfg, specAbs, outDir);

        if (result.Stdout.Contains("ERROR")) Console.WriteLine(result.Stdout);
        else Console.WriteLine(result.Stdout.Contains("REPORT:") ? "  [blender] build OK (report received)" : result.Stdout.ToString().Trim());

        var status = result.ExitCode switch
        {
            0 => "generated",
            2 => "validated_failed",
            _ => "error",
        };
        var assetReg = AssetRegistry.Load(repoRoot);
        assetReg.Record(
            assetId: def.Id,
            assetType: def.Type,
            template: def switch { HeroDefinition h => "HERO_TEMPLATE_V1", _ => def.Type.ToUpperInvariant() + "_TEMPLATE_V1" },
            styleRef: def switch
            {
                HeroDefinition h => h.StyleRef,
                MinionDefinition m => m.StyleRef,
                TowerDefinition t => t.StyleRef,
                MonsterDefinition mo => mo.StyleRef,
                _ => "MOBA_FANTASY_V1",
            },
            contentVersion: specVersion,
            sourceDslPath: Path.Combine("content", "examples", $"{def.Id}.json"),
            specPath: specRel,
            glbPath: Path.Combine("moba-asset-factory", "output", def.Type, def.Id, "model.glb"),
            previewPath: Path.Combine("moba-asset-factory", "output", "preview", def.Id, "preview.png"),
            generatorVersion: "0.1.0",
            blenderVersion: cfg.Blender?.Version ?? "?",
            status: status,
            triangles: result.Triangles,
            validated: result.ValidationPassed);

        Console.WriteLine($"  report: exit={result.ExitCode} triangles={result.Triangles?.ToString() ?? "?"} validated={result.ValidationPassed}");
        return result.ValidationPassed ? 0 : 1;
    }

    private static int RunValidate(AssetFactoryConfig cfg, ContentRegistry registry, string repoRoot, string[] args)
    {
        if (args.Length < 2) return Error("usage: moba asset validate <type> <id>");
        var type = args[0].ToLowerInvariant();
        var id = args[1].ToLowerInvariant();
        var outDir = Path.Combine(repoRoot, cfg.Project!.GeneratedAssetRoot, type, id);
        var reportPath = Path.Combine(outDir, "report.json");
        if (!File.Exists(reportPath))
        {
            Console.WriteLine($"[asset] no report for {type}:{id} — run generate first");
            return 1;
        }
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(reportPath));
        var root = doc.RootElement;
        if (!root.TryGetProperty("validation", out var v))
        {
            Console.WriteLine($"[asset] {id}: no validation data");
            return 1;
        }
        var passed = v.GetProperty("passed").GetBoolean();
        var tri = v.GetProperty("triangles").GetInt32();
        Console.WriteLine($"[asset] {id}: triangles={tri} validated={passed}");
        foreach (var check in v.GetProperty("checks").EnumerateArray())
        {
            var kind = check.GetProperty("kind").GetString();
            var ok = check.GetProperty("passed").GetBoolean();
            var tag = ok ? "PASS" : "FAIL";
            Console.WriteLine($"    [{tag}] {kind}: {check.GetProperty("message").GetString()}");
        }
        return passed ? 0 : 1;
    }

    private static int RunHistory(string repoRoot, string[] args)
    {
        if (args.Length < 2) return Error("usage: moba asset history <type> <id>");
        var id = args[1].ToLowerInvariant();
        var registry = AssetRegistry.Load(repoRoot);
        if (registry.Assets[id] is not System.Text.Json.Nodes.JsonObject entry)
        {
            Console.WriteLine($"no history for {id}");
            return 1;
        }
        Console.WriteLine($"{id} v{entry["contentVersion"]} status={entry["generationStatus"]} validated={entry["validationStatus"]}");
        Console.WriteLine($"  dsl={entry["sourceDslPath"]} spec={entry["generationSpecPath"]}");
        if (entry["history"] is System.Text.Json.Nodes.JsonArray arr)
        {
            foreach (var h in arr)
            {
                var at = h?["at"]?.ToString();
                var st = h?["status"]?.ToString();
                var v = h?["contentVersion"]?.ToString();
                Console.WriteLine($"  {at} contentVersion={v} status={st}");
            }
        }
        return 0;
    }

    private static int RunList(string repoRoot, ContentRegistry registry)
    {
        var reg = AssetRegistry.Load(repoRoot);
        Console.WriteLine($"generated assets registered: {reg.Count}");
        if (reg.Count > 0) Console.WriteLine(reg.ListSummary());

        // placeholder inventory from runtime manifest
        var manifestPath = Path.Combine(repoRoot, "content", "assets", "manifest.json");
        if (File.Exists(manifestPath))
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifestPath));
            var assets = doc.RootElement.GetProperty("assets");
            var placeholders = assets.EnumerateObject().Count(p => p.Value.GetProperty("validationStatus").GetString() != "approved");
            Console.WriteLine($"placeholder runtime assets: {placeholders}");
        }
        return 0;
    }

    private static int Error(string msg)
    {
        Console.Error.WriteLine(msg);
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("moba asset — procedural 3D asset factory");
        Console.WriteLine("  moba asset blender setup|check            bootstrap Blender");
        Console.WriteLine("  moba asset spec <type> <id>               ensure generation spec");
        Console.WriteLine("  moba asset spec <type> <id> --print       show resolved spec");
        Console.WriteLine("  moba asset generate <type> <id>           run Blender headless (GLB+preview+report)");
        Console.WriteLine("  moba asset validate <type> <id>           print validation report");
        Console.WriteLine("  moba asset history <type> <id>            lifecycle history");
        Console.WriteLine("  moba asset list                          registered assets + placeholders");
    }
}