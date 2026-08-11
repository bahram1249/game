using System.Reflection;
using Moba.Server.Content;
using Moba.Server.Simulation;

var contentRoot = FindContentRoot();
var registry = ContentLoader.Load(contentRoot);

var issues = ContentValidator.Validate(registry);
foreach (var issue in issues)
{
    Console.Error.WriteLine($"[VALIDATION] {issue.Kind} {issue.Id}: {issue.Message}");
}

Console.WriteLine($"Content loaded from {contentRoot}");
Console.WriteLine($"  heroes={registry.Heroes.Count} abilities={registry.Abilities.Count} items={registry.Items.Count} minions={registry.Minions.Count} towers={registry.Towers.Count} maps={registry.Maps.Count} styles={registry.Styles.Count}");
Console.WriteLine($"  validation issues={issues.Count}");

if (issues.Count > 0)
{
    return 1;
}

var loop = new GameLoop(GameLoop.DefaultTickRate, tick =>
{
    if (tick % 10 == 0)
    {
        Console.WriteLine($"[SIM] tick {tick} @ {GameLoop.DefaultTickRate}hz");
    }
});

loop.Run(TimeSpan.FromSeconds(1));
Console.WriteLine("[SIM] loop complete");
return 0;

static string FindContentRoot()
{
    var search = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    while (search is not null)
    {
        var candidate = Path.Combine(search, "content", "style", "STYLE_BIBLE_V1.json");
        if (File.Exists(candidate))
        {
            return Path.GetDirectoryName(Path.GetDirectoryName(candidate))!;
        }

        search = Path.GetDirectoryName(search);
    }

    return Path.Combine(Directory.GetCurrentDirectory(), "content");
}
