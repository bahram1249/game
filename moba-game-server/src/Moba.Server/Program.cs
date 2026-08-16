using System.Reflection;
using Moba.Server.Content;
using Moba.Server.Networking;
using Moba.Server.Simulation;

var port = ParsePort(args);
var botTeams = ParseBotTeams(args);
var contentRoot = FindContentRoot();
var registry = ContentLoader.Load(contentRoot);

var issues = ContentValidator.Validate(registry);
foreach (var issue in issues)
{
    Console.Error.WriteLine($"[VALIDATION] {issue.Kind} {issue.Id}: {issue.Message}");
}

Console.WriteLine($"Content loaded from {contentRoot}");
Console.WriteLine($"  heroes={registry.Heroes.Count} abilities={registry.Abilities.Count} items={registry.Items.Count} minions={registry.Minions.Count} towers={registry.Towers.Count} maps={registry.Maps.Count} waves={registry.Waves.Count} styles={registry.Styles.Count}");
Console.WriteLine($"  validation issues={issues.Count}");

if (issues.Count > 0)
{
    return 1;
}

var sim = new MatchSimulation(registry);
FillBots(sim, botTeams);
using var server = new TcpGameServer(sim, registry, port);
server.Start();
Console.WriteLine($"[NET] listening on 0.0.0.0:{server.LocalPort}");

var loop = new GameLoop(GameLoop.DefaultTickRate, tick =>
{
    sim.Tick(1.0f / GameLoop.DefaultTickRate);
    if (tick % 10 == 0)
    {
        server.BroadcastSnapshot(tick);
    }
    if (tick % 300 == 0)
    {
        Console.WriteLine($"[SIM] tick {tick} @ {GameLoop.DefaultTickRate}hz players={sim.PlayerCount} entities={sim.Entities.Count} victory={sim.VictoryTeam}");
    }
});

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

loop.Run(TimeSpan.FromHours(24), cts.Token);
Console.WriteLine("[NET] shutting down");
return 0;

static int ParsePort(string[] args)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] == "--port" && int.TryParse(args[i + 1], out var port))
        {
            return port;
        }
    }
    return TcpGameServer.DefaultPort;
}

static (int Blue, int Red) ParseBotTeams(string[] args)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] == "--bots" && int.TryParse(args[i + 1], out var total))
        {
            return (total, total);
        }
    }
    return (0, 0);
}

static void FillBots(MatchSimulation sim, (int Blue, int Red) bots)
{
    var blueHeroes = new[] { "hero_iron_guardian", "hero_blade_dancer", "hero_fire_mage" };
    var redHeroes = new[] { "hero_shadow_blade", "hero_arcane_archer", "hero_iron_guardian" };
    var seq = 0;
    for (var i = 0; i < bots.Blue; i++)
    {
        var hero = blueHeroes[i % blueHeroes.Length];
        if (sim.AddBot($"bot_b{i}", "Bot", 0, hero) is { } b)
        {
            Console.WriteLine($"[BOT] {b.PlayerId} ({b.HeroId}) team 0");
            seq++;
        }
    }
    for (var i = 0; i < bots.Red; i++)
    {
        var hero = redHeroes[i % redHeroes.Length];
        if (sim.AddBot($"bot_r{i}", "Bot", 1, hero) is { } b)
        {
            Console.WriteLine($"[BOT] {b.PlayerId} ({b.HeroId}) team 1");
            seq++;
        }
    }
}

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
