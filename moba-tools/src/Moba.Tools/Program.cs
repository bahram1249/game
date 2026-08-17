using System.Reflection;
using Moba.Server.Content;
using Moba.Tools;

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

var contentRoot = FindContentRoot();
var promptsRoot = FindPromptsRoot();
var assetsRoot = FindAssetsRoot();

var registry = ContentLoader.Load(contentRoot);

switch (args[0].ToLowerInvariant())
{
    case "validate":
        return RunValidate(registry);

    case "prompts":
        return RunPrompts(registry, promptsRoot);

    case "assets":
        return RunAssets(registry, assetsRoot, args);

    case "docs":
        return RunDocs(registry);

    case "asset":
        return Moba.Tools.AssetFactory.AssetFactoryCommands.Run(args, registry, FindRepoRoot());

    default:
        PrintUsage();
        return 1;
}

static int RunValidate(ContentRegistry registry)
{
    var issues = ContentValidator.Validate(registry);
    Console.WriteLine($"Content: heroes={registry.Heroes.Count} abilities={registry.Abilities.Count} items={registry.Items.Count} minions={registry.Minions.Count} towers={registry.Towers.Count} maps={registry.Maps.Count} waves={registry.Waves.Count} styles={registry.Styles.Count}");
    foreach (var issue in issues)
    {
        Console.WriteLine($"[VALIDATION] {issue.Kind} {issue.Id}: {issue.Message}");
    }
    Console.WriteLine($"validation issues={issues.Count}");
    return issues.Count == 0 ? 0 : 1;
}

static int RunPrompts(ContentRegistry registry, string promptsRoot)
{
    var gen = new PromptGenerator(registry, promptsRoot);
    var prompts = gen.GenerateAll();
    foreach (var p in prompts)
    {
        Console.WriteLine($"=== {p.AssetType}: {p.AssetId} (template {p.TemplateId}) ===");
        Console.WriteLine(p.Prompt);
        Console.WriteLine();
    }
    Console.WriteLine($"generated {prompts.Count} prompts");
    return 0;
}

static int RunAssets(ContentRegistry registry, string assetsRoot, string[] args)
{
    var validator = new AssetValidator(registry, assetsRoot);
    var issues = validator.ValidateAll();
    foreach (var issue in issues)
    {
        Console.WriteLine($"[ASSET] {issue.Kind} {issue.AssetId}: {issue.Message}");
    }
    Console.WriteLine($"asset issues={issues.Count} (references: {registry.Heroes.Count + registry.Minions.Count + registry.Towers.Count + registry.Items.Count})");

    if (args.Contains("--placeholders"))
    {
        var manifest = Path.Combine(assetsRoot, "assets", "manifest.json");
        var placeholders = 0;
        if (File.Exists(manifest))
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifest));
            var assets = doc.RootElement.GetProperty("assets");
            foreach (var prop in assets.EnumerateObject())
            {
                if (prop.Value.TryGetProperty("validationStatus", out var vs) && vs.GetString() != "approved")
                {
                    placeholders++;
                }
            }
        }
        Console.WriteLine($"placeholder (unapproved) assets={placeholders} — run Meshy + update manifest.json to clear");
    }
    return issues.Count == 0 ? 0 : 1;
}

static int RunDocs(ContentRegistry registry)
{
    var gen = new DocsGenerator(registry);
    var docs = gen.GenerateAll();
    var docsRoot = Path.Combine(FindRepoRoot(), "docs", "gameplay");
    foreach (var kv in docs)
    {
        var path = Path.Combine(docsRoot, kv.Key + ".md");
        File.WriteAllText(path, kv.Value);
        Console.WriteLine($"wrote {path} ({kv.Value.Length} bytes)");
    }
    return 0;
}

static void PrintUsage()
{
    Console.WriteLine("moba-tools content CLI");
    Console.WriteLine("  validate                  validate DSL content + references");
    Console.WriteLine("  prompts                   resolve Meshy prompt templates from content");
    Console.WriteLine("  assets                    check GLB references/naming/format");
    Console.WriteLine("  docs                      regenerate gameplay docs from content");
    Console.WriteLine("  asset <sub>               procedural 3D asset factory (see: moba asset)");
}

static string FindRepoRoot()
{
    var search = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    while (search is not null)
    {
        if (File.Exists(Path.Combine(search, "project.manifest.json")))
        {
            return search;
        }
        search = Path.GetDirectoryName(search);
    }
    return Directory.GetCurrentDirectory();
}

static string FindContentRoot()
{
    var repo = FindRepoRoot();
    var candidate = Path.Combine(repo, "content");
    return File.Exists(Path.Combine(candidate, "style", "STYLE_BIBLE_V1.json")) ? candidate : repo;
}

static string FindPromptsRoot()
{
    var repo = FindRepoRoot();
    var candidate = Path.Combine(repo, "ai", "prompts");
    return Directory.Exists(candidate) ? candidate : Path.Combine(repo, "ai", "prompts");
}

static string FindAssetsRoot()
{
    var repo = FindRepoRoot();
    return Path.Combine(repo, "content");
}
