using System.Net.Sockets;
using System.Text;
using Moba.Server.Content;
using Moba.Server.Networking;
using Moba.Server.Simulation;

namespace Moba.Server.Tests;

public class NetworkingTests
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

    private static ContentRegistry LoadContent() => ContentLoader.Load(FindContentRoot());

    private static MatchSimulation CreateSim(ContentRegistry registry) => new(registry);

    [Fact]
    public void ParseClient_ParsesJoin()
    {
        var msg = Protocol.ParseClient("{\"type\":\"join\",\"name\":\"alice\",\"team\":1}");

        Assert.Equal(ClientMessageKind.Join, msg.Kind);
        Assert.Equal("alice", msg.Join!.Name);
        Assert.Equal(1, msg.Join.Team);
    }

    [Fact]
    public void ParseClient_ParsesIntentWithMoveAndCast()
    {
        var msg = Protocol.ParseClient("{\"type\":\"intent\",\"seq\":7,\"move\":{\"x\":0.5,\"z\":-1.0},\"cast\":{\"slot\":\"q\",\"targetX\":10,\"targetZ\":15}}");

        Assert.Equal(ClientMessageKind.Intent, msg.Kind);
        Assert.Equal(7, msg.Intent!.Seq);
        Assert.Equal(0.5f, msg.Intent.Move!.X);
        Assert.Equal(-1.0f, msg.Intent.Move.Z);
        Assert.Equal("q", msg.Intent.Cast!.Slot);
    }

    [Fact]
    public void ParseClient_UnknownType_ReturnsUnknown()
    {
        var msg = Protocol.ParseClient("{\"type\":\"nope\"}");

        Assert.Equal(ClientMessageKind.Unknown, msg.Kind);
    }

    [Fact]
    public void ParseClient_GarbageJson_ReturnsUnknown()
    {
        var msg = Protocol.ParseClient("not json");

        Assert.Equal(ClientMessageKind.Unknown, msg.Kind);
    }

    [Fact]
    public void SerializeSnapshot_RoundTripsEntityCount()
    {
        var snapshot = new SnapshotMessage(42, 100, 50, 2, -1, new[]
        {
            new EntitySnapshot("p1", "hero", "hero_fire_mage", "blue", 0, -20f, -20f, 550f, 550f, 350f, 350f, 1),
            new EntitySnapshot("mn_1", "minion", "", "red", 1, 10f, 10f, 420f, 420f, 0f, 0f, 0),
        });

        var json = Protocol.SerializeSnapshot(snapshot);

        Assert.Contains("\"tick\":42", json);
        Assert.Contains("\"heroId\":\"hero_fire_mage\"", json);
        Assert.Contains("\"type\":\"minion\"", json);
        Assert.Contains("\"victory\":-1", json);
    }

    [Fact]
    public void Simulation_AddPlayer_AppliesHeroStats()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);

        Assert.Equal("hero_fire_mage", player.HeroId);
        Assert.Equal(550f, player.MaxHp);
        Assert.Equal(0, player.Team);
        Assert.Single(sim.Players);
    }

    [Fact]
    public void Simulation_MoveIntent_MovesHero()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);
        var start = player.Position;

        sim.ApplyIntent("p1", 1, new IntentMove(1f, 0f), null, null, null);
        sim.Tick(1f / 30f);

        Assert.True(player.Position.X > start.X, "hero should move along +X");
    }

    [Fact]
    public void Simulation_StaleIntentSeq_IsIgnored()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);
        var start = player.Position;

        sim.ApplyIntent("p1", 5, new IntentMove(1f, 0f), null, null, null);
        sim.ApplyIntent("p1", 3, new IntentMove(0f, 0f), null, null, null);
        sim.Tick(1f / 30f);

        Assert.True(player.Position.X > start.X, "stale (lower seq) intent should not override");
    }

    [Fact]
    public void Simulation_MinionWaves_SpawnAfterFirstSpawnTime()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);

        for (var i = 0; i < 30 * 16; i++)
        {
            sim.Tick(1f / 30f);
        }

        Assert.True(sim.Entities.Count(e => e.Type == "minion") > 0, "minions should spawn after firstSpawnTime");
    }

    [Fact]
    public void Simulation_BuyItem_RequiresGold()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_warblade"));

        Assert.Empty(player.Inventory);
        Assert.Equal(0, player.Gold);
    }

    [Fact]
    public void Simulation_BuyItem_GrantsStatsWithGold()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0);
        player.Gold = 5000;

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_warblade"));

        Assert.Single(player.Inventory);
        Assert.Equal(5000 - 1300, player.Gold);
        Assert.Equal(550f, player.MaxHp);
        Assert.True(player.Attack > 0f);
    }

    [Fact]
    public async Task TcpServer_JoinAndSnapshot_RoundTrips()
    {
        var registry = LoadContent();
        var sim = CreateSim(registry);
        using var server = new TcpGameServer(sim, registry, 0);
        server.Start();

        using var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", server.LocalPort);
        var stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.UTF8);
        var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        await writer.WriteLineAsync("{\"type\":\"join\",\"name\":\"bob\",\"team\":0}");

        var welcome = await reader.ReadLineAsync();
        Assert.Contains("\"type\":\"welcome\"", welcome);
        Assert.Contains("\"heroId\":\"hero_fire_mage\"", welcome);

        await writer.WriteLineAsync("{\"type\":\"intent\",\"seq\":1,\"move\":{\"x\":1,\"z\":0}}");

        for (var i = 0; i < 30; i++)
        {
            sim.Tick(1f / 30f);
        }
        server.BroadcastSnapshot(300);

        var snapshot = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2));
        Assert.Contains("\"type\":\"snapshot\"", snapshot);
        Assert.Contains("\"heroId\":\"hero_fire_mage\"", snapshot);
    }

    private static async Task<string> ReadLineWithTimeout(StreamReader reader, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var task = reader.ReadLineAsync(cts.Token);
        return await task;
    }
}
