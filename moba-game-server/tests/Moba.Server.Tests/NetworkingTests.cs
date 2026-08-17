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
        var snapshot = new SnapshotMessage(42, 100, 50, 2, 1, "{\"q\":2}", -1, "base_destroyed", true, 600.0, new[]
        {
            new EntitySnapshot("p1", "hero", "hero_fire_mage", "blue", 0, -20f, -20f, 550f, 550f, 350f, 350f, 1, 3, 1, 1, "{\"q\":2}"),
            new EntitySnapshot("mn_1", "minion", "", "red", 1, 10f, 10f, 420f, 420f, 0f, 0f, 0, 0, 0, 0, "{}"),
        }, Array.Empty<string>());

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
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");

        Assert.NotNull(player);
        Assert.Equal("hero_fire_mage", player!.HeroId);
        Assert.Equal(550f, player.MaxHp);
        Assert.Equal(0, player.Team);
        Assert.Single(sim.Players);
    }

    [Fact]
    public void Simulation_5v5_AssignsDistinctHeroesPerTeam()
    {
        var sim = CreateSim(LoadContent());
        var heroIds = new HashSet<string>();

        for (var i = 0; i < 5; i++)
        {
            var player = sim.AddPlayer($"b{i}", "blue", 0);
            Assert.NotNull(player);
            heroIds.Add(player!.HeroId);
        }

        Assert.Equal(5, heroIds.Count);
        Assert.Equal(5, sim.PlayerCount);
    }

    [Fact]
    public void Simulation_5v5_RejectsSixthPlayerOnTeam()
    {
        var sim = CreateSim(LoadContent());
        for (var i = 0; i < 5; i++)
        {
            sim.AddPlayer($"b{i}", "blue", 0);
        }

        var sixth = sim.AddPlayer("b6", "blue", 0);

        Assert.Null(sixth);
        Assert.Equal(5, sim.PlayerCount);
    }

    [Fact]
    public void Simulation_RequestedHero_IsHonored()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 1, "hero_shadow_blade");

        Assert.NotNull(player);
        Assert.Equal("hero_shadow_blade", player!.HeroId);
    }

    [Fact]
    public void Simulation_InvalidHero_FallsBackToAssigned()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_nonexistent");

        Assert.NotNull(player);
        Assert.True(player!.HeroId.Length > 0);
    }

    [Fact]
    public void Simulation_MoveIntent_MovesHero()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0)!;
        var start = player.Position;

        sim.ApplyIntent("p1", 1, new IntentMove(1f, 0f), null, null, null);
        sim.Tick(1f / 30f);

        Assert.True(player.Position.X > start.X, "hero should move along +X");
    }

    [Fact]
    public void Simulation_StaleIntentSeq_IsIgnored()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0)!;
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
        sim.AddPlayer("p1", "alice", 0);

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
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");
        Assert.NotNull(player);
        player!.Gold = 5000;

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_long_sword"));
        sim.ApplyIntent("p1", 2, null, null, null, new IntentBuy("item_cloth_armor"));
        sim.ApplyIntent("p1", 3, null, null, null, new IntentBuy("item_warblade"));

        Assert.Single(player.Inventory);
        Assert.Contains("item_warblade", player.Inventory);
        Assert.Equal(5000 - 500 - 400 - (1300 - 500 - 400), player.Gold);
        Assert.True(player.Armor > 18f, "cloth armor should apply armor");
        Assert.True(player.Attack > 48f, "warblade attack should apply");
    }

    [Fact]
    public void Simulation_BuyRecipe_ConsumesOwnedComponents()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");
        Assert.NotNull(player);
        player!.Gold = 5000;

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_long_sword"));
        sim.ApplyIntent("p1", 2, null, null, null, new IntentBuy("item_cloth_armor"));
        sim.ApplyIntent("p1", 3, null, null, null, new IntentBuy("item_warblade"));

        Assert.Single(player.Inventory);
        Assert.Contains("item_warblade", player.Inventory);
    }

    [Fact]
    public void Simulation_BuyRecipe_WithoutComponents_Fails()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");
        Assert.NotNull(player);
        player!.Gold = 5000;

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_warblade"));

        Assert.Empty(player.Inventory);
    }

    [Fact]
    public void Simulation_SellItem_RefundsGoldAndRemovesStats()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");
        Assert.NotNull(player);
        player!.Gold = 5000;

        sim.ApplyIntent("p1", 1, null, null, null, new IntentBuy("item_long_sword"));
        var attackWithItem = player.Attack;
        sim.ApplyIntent("p1", 2, null, null, null, null, null, new IntentSell("item_long_sword"));

        Assert.Empty(player.Inventory);
        Assert.True(player.Gold >= 5000 - 500 + 350, "sell should refund sellPrice");
        Assert.True(player.Attack < attackWithItem, "selling should remove item attack");
    }

    [Fact]
    public void Simulation_CastAbility_DamagesEnemiesInRadius()
    {
        var sim = CreateSim(LoadContent());
        var caster = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        caster.Mana = caster.MaxMana;
        var target = sim.AddPlayer("p2", "bob", 1, "hero_iron_guardian")!;
        target.Position = caster.Position + new SimVec(2, 0);
        var before = target.Hp;

        sim.ApplyIntent("p1", 1, null, new IntentCast("q", target.Position.X, target.Position.Z), null, null);

        Assert.True(target.Hp < before, "ability damage applied to enemy in radius");
    }

    [Fact]
    public void Simulation_CastAbility_CannotHitOwnTeam()
    {
        var sim = CreateSim(LoadContent());
        var caster = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        caster.Mana = caster.MaxMana;
        var ally = sim.AddPlayer("p2", "bob", 0, "hero_iron_guardian")!;
        ally.Position = caster.Position + new SimVec(2, 0);
        var before = ally.Hp;

        sim.ApplyIntent("p1", 1, null, new IntentCast("q", ally.Position.X, ally.Position.Z), null, null);

        Assert.Equal(before, ally.Hp);
    }

    [Fact]
    public void Simulation_AddBot_MovesTowardEnemyAndFights()
    {
        var sim = CreateSim(LoadContent());
        var bot = sim.AddBot("bot1", "Bot", 0, "hero_fire_mage");
        Assert.NotNull(bot);
        Assert.True(bot!.IsBot);
        var enemy = sim.AddPlayer("p1", "alice", 1, "hero_iron_guardian");
        Assert.NotNull(enemy);
        enemy!.Position = bot.Position + new SimVec(3, 0);

        var start = bot.Position;
        for (var i = 0; i < 30 * 8; i++)
        {
            sim.Tick(1f / 30f);
        }

        Assert.True(bot.Position.Distance(start) > 0.5f, "bot should move toward enemy");
        Assert.True(bot.Position.Distance(enemy.Position) < start.Distance(enemy.Position), "bot should close distance");
    }

    [Fact]
    public void Simulation_BotKillsEnemyHero_GrantsRewards()
    {
        var sim = CreateSim(LoadContent());
        var bot = sim.AddBot("bot1", "Bot", 0, "hero_shadow_blade");
        var enemy = sim.AddPlayer("p1", "alice", 1, "hero_fire_mage");
        enemy!.Position = bot!.Position + new SimVec(2, 0);

        for (var i = 0; i < 30 * 60 && !enemy.IsDead; i++)
        {
            sim.Tick(1f / 30f);
        }

        Assert.True(enemy.IsDead, "bot should eventually kill the enemy hero");
        Assert.True(bot.Kills >= 1, "bot should get kill credit");
    }

    [Fact]
    public void Simulation_AddBot_FillsTeamToCap()
    {
        var sim = CreateSim(LoadContent());
        for (var i = 0; i < 5; i++)
        {
            Assert.NotNull(sim.AddBot($"bot{i}", "Bot", 0));
        }
        Assert.Null(sim.AddBot("bot6", "Bot", 0));
        Assert.Equal(5, sim.PlayerCount);
    }

    [Fact]
    public void Simulation_CastAbility_AppliesStunStatus()
    {
        var sim = CreateSim(LoadContent());
        var caster = sim.AddPlayer("p1", "alice", 0, "hero_iron_guardian")!;
        caster.Mana = caster.MaxMana;
        var target = sim.AddPlayer("p2", "bob", 1, "hero_fire_mage")!;
        target.Position = caster.Position + new SimVec(2, 0);

        sim.ApplyIntent("p1", 1, null, new IntentCast("e", target.Position.X, target.Position.Z), null, null);
        var entity = sim.Entities.First(e => e.Id == "p2");

        Assert.True(entity.HasStatus("stun"), "pulverize (E) applies stun");
    }

    [Fact]
    public void Simulation_HeroDeath_SetsRespawnTimerAndIsDead()
    {
        var sim = CreateSim(LoadContent());
        var attacker = sim.AddPlayer("p1", "alice", 0, "hero_shadow_blade")!;
        var victim = sim.AddPlayer("p2", "bob", 1, "hero_fire_mage")!;
        victim.Position = attacker.Position + new SimVec(2, 0);

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack("p2"), null);
        for (var i = 0; i < 30 * 60; i++)
        {
            sim.Tick(1f / 30f);
            if (victim.IsDead) break;
        }

        Assert.True(victim.IsDead, "victim should die");
        Assert.True(victim.RespawnTimer > 0f, "respawn timer should be set");
        Assert.Equal(1, victim.Deaths);
    }

    [Fact]
    public void Simulation_KillGrantsGoldAndXpToAttacker()
    {
        var sim = CreateSim(LoadContent());
        var attacker = sim.AddPlayer("p1", "alice", 0, "hero_shadow_blade")!;
        var victim = sim.AddPlayer("p2", "bob", 1, "hero_fire_mage")!;
        victim.Position = attacker.Position + new SimVec(2, 0);

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack("p2"), null);
        for (var i = 0; i < 30 * 60; i++)
        {
            sim.Tick(1f / 30f);
            if (victim.IsDead) break;
        }

        Assert.True(attacker.Gold >= 250, "attacker should earn kill gold");
        Assert.Equal(1, attacker.Kills);
    }

    [Fact]
    public void Simulation_HeroRespawnsAtBase()
    {
        var sim = CreateSim(LoadContent());
        var attacker = sim.AddPlayer("p1", "alice", 0, "hero_shadow_blade")!;
        var victim = sim.AddPlayer("p2", "bob", 1, "hero_fire_mage")!;
        victim.Position = attacker.Position + new SimVec(2, 0);

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack("p2"), null);
        var dead = false;
        for (var i = 0; i < 30 * 60 && !dead; i++)
        {
            sim.Tick(1f / 30f);
            dead = victim.IsDead;
        }
        Assert.True(dead, "victim should die");

        for (var i = 0; i < 30 * 15; i++)
        {
            sim.Tick(1f / 30f);
            if (!victim.IsDead) break;
        }

        Assert.False(victim.IsDead, "victim should respawn after delay");
        Assert.Equal(victim.MaxHp, victim.Hp);
        Assert.True(victim.Position.X > 20f, "respawned at red spawn (far from blue attacker)");
    }

    [Fact]
    public void Simulation_MatchTimerExpiry_EndsMatch()
    {
        var sim = new MatchSimulation(LoadContent(), matchDuration: 5f);
        sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");

        for (var i = 0; i < 30 * 10; i++)
        {
            sim.Tick(1f / 30f);
            if (sim.IsOver) break;
        }

        Assert.True(sim.IsOver, "match should end after timer expiry");
        Assert.Equal("time_expired", sim.VictoryReason);
        Assert.True(sim.VictoryTeam is 0 or 1);
    }

    [Fact]
    public void Simulation_AfterVictory_TicksStopAdvancing()
    {
        var sim = new MatchSimulation(LoadContent(), matchDuration: 3f);
        sim.AddPlayer("p1", "alice", 0, "hero_fire_mage");

        for (var i = 0; i < 30 * 10; i++)
        {
            sim.Tick(1f / 30f);
            if (sim.IsOver) break;
        }
        var tickAtOver = sim.TickCount;

        for (var i = 0; i < 30; i++)
        {
            sim.Tick(1f / 30f);
        }

        Assert.Equal(tickAtOver, sim.TickCount);
        Assert.True(sim.MatchTimeRemaining <= 0);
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

        await writer.WriteLineAsync("{\"type\":\"join\",\"name\":\"bob\",\"team\":0,\"heroId\":\"hero_fire_mage\"}");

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

    [Fact]
    public async Task TcpServer_RejectsJoinWhenTeamFull()
    {
        var registry = LoadContent();
        var sim = CreateSim(registry);
        using var server = new TcpGameServer(sim, registry, 0);
        server.Start();

        for (var i = 0; i < 5; i++)
        {
            using var c = new TcpClient();
            await c.ConnectAsync("127.0.0.1", server.LocalPort);
            var w = new StreamWriter(c.GetStream(), Encoding.UTF8) { AutoFlush = true };
            await w.WriteLineAsync($"{{\"type\":\"join\",\"name\":\"b{i}\",\"team\":0}}");
        }
        await Task.Delay(100);

        using var sixth = new TcpClient();
        await sixth.ConnectAsync("127.0.0.1", server.LocalPort);
        var sw = new StreamWriter(sixth.GetStream(), Encoding.UTF8) { AutoFlush = true };
        var sr = new StreamReader(sixth.GetStream(), Encoding.UTF8);
        await sw.WriteLineAsync("{\"type\":\"join\",\"name\":\"b6\",\"team\":0}");

        var error = await ReadLineWithTimeout(sr, TimeSpan.FromSeconds(2));

        Assert.Contains("\"type\":\"error\"", error);
        Assert.Equal(5, sim.PlayerCount);
    }

    [Fact]
    public async Task TcpServer_FirstSnapshot_IsFull()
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
        _ = await reader.ReadLineAsync(); // welcome

        server.BroadcastSnapshot(1);

        var snapshot = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2));
        Assert.Contains("\"full\":true", snapshot);
    }

    [Fact]
    public async Task TcpServer_SecondSnapshot_IsDelta_AndSmaller()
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
        _ = await reader.ReadLineAsync(); // welcome

        server.BroadcastSnapshot(1);
        _ = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2)); // full

        server.BroadcastSnapshot(2);
        var delta = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2));

        Assert.Contains("\"full\":false", delta);
        Assert.DoesNotContain("\"type\":\"tower\"", delta, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TcpServer_DeltaSnapshot_OntainsRemovedWhenEntityDisappears()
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
        _ = await reader.ReadLineAsync(); // welcome

        server.BroadcastSnapshot(1);
        _ = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2)); // full

        for (var i = 0; i < 30 * 16; i++)
        {
            sim.Tick(1f / 30f);
        }

        server.BroadcastSnapshot(2);
        var delta = await ReadLineWithTimeout(reader, TimeSpan.FromSeconds(2));

        Assert.Contains("\"full\":false", delta);
        Assert.Contains("\"removed\":[", delta);
    }

    private static async Task<string> ReadLineWithTimeout(StreamReader reader, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        var task = reader.ReadLineAsync(cts.Token);
        return await task;
    }

    [Fact]
    public void Simulation_LevelUp_ScalesStatsAndGrantsAbilityPoint()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        var baseAttack = player.Attack;
        var baseMaxHp = player.MaxHp;
        var baseMana = player.MaxMana;

        player.LevelUp();
        player.LevelUp();

        Assert.Equal(3, player.Level);
        Assert.True(player.Attack > baseAttack, "attack should scale with level");
        Assert.True(player.MaxHp > baseMaxHp, "hp should scale with level");
        Assert.True(player.MaxMana > baseMana, "mana should scale with level");
        Assert.Equal(2, player.AbilityPoints);
    }

    [Fact]
    public void Simulation_SpendAbilityPoint_RaisesRank()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        player.AbilityPoints = 1;

        Assert.True(player.SpendAbilityPoint("q"));
        Assert.Equal(2, player.GetRank("q"));
        Assert.Equal(0, player.AbilityPoints);
    }

    [Fact]
    public void Simulation_SpendAbilityPoint_CapsUltimateAt3()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        player.AbilityPoints = 9;

        for (var i = 0; i < 5; i++) player.SpendAbilityPoint("r");
        Assert.Equal(3, player.GetRank("r"));
        Assert.True(player.AbilityPoints > 0, "points beyond ultimate cap should remain");
    }

    [Fact]
    public void Simulation_ManaRegens_OverTime()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        player.Mana = 0f;
        player.ManaRegen = 10f;

        for (var i = 0; i < 30 * 5; i++) sim.Tick(1f / 30f);

        Assert.True(player.Mana > 0f, "mana should regenerate");
        Assert.True(player.Mana <= player.MaxMana, "mana should not exceed max");
    }

    [Fact]
    public void Simulation_RankedAbility_DealsMoreDamage()
    {
        var sim = CreateSim(LoadContent());
        var caster = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        caster.Mana = caster.MaxMana;

        var target1 = sim.AddPlayer("p2", "bob", 1, "hero_shadow_blade")!;
        target1.Position = caster.Position + new SimVec(3, 0);
        var rank1Before = target1.Hp;
        sim.ApplyIntent("p1", 1, null, new IntentCast("q", target1.Position.X, target1.Position.Z), null, null);
        var rank1Loss = rank1Before - target1.Hp;

        caster.AbilityPoints = 1;
        caster.SpendAbilityPoint("q");
        var target2 = sim.AddPlayer("p3", "carl", 1, "hero_shadow_blade")!;
        target2.Position = caster.Position + new SimVec(-3, 0);
        var rank2Before = target2.Hp;
        sim.ApplyIntent("p1", 2, null, new IntentCast("q", target2.Position.X, target2.Position.Z), null, null);
        var rank2Loss = rank2Before - target2.Hp;

        Assert.Equal(2, caster.GetRank("q"));
        Assert.True(rank2Loss > rank1Loss, $"rank 2 ({rank2Loss}) should out-damage rank 1 ({rank1Loss})");
    }

    [Fact]
    public void Simulation_PassiveGold_AccruesPerSecond()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        var start = player.Gold;

        for (var i = 0; i < 30 * 10; i++) sim.Tick(1f / 30f);

        Assert.True(player.Gold >= start + 10, $"should accrue ~2 gold/sec over 10s, got {player.Gold - start}");
    }

    [Fact]
    public void Simulation_HeroKill_SharedRewardsToNearbyAlly()
    {
        var sim = CreateSim(LoadContent());
        var killer = sim.AddPlayer("p1", "alice", 0, "hero_shadow_blade")!;
        var ally = sim.AddPlayer("p2", "zoe", 0, "hero_fire_mage")!;
        var victim = sim.AddPlayer("p3", "bob", 1, "hero_iron_guardian")!;
        victim.Position = killer.Position + new SimVec(2, 0);
        ally.Position = killer.Position + new SimVec(1, 0);
        var allyGoldStart = ally.Gold;

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack("p3"), null);
        for (var i = 0; i < 30 * 90; i++)
        {
            sim.Tick(1f / 30f);
            if (victim.IsDead) break;
        }

        Assert.True(victim.IsDead, "victim should die");
        Assert.True(ally.Gold > allyGoldStart, "nearby ally should earn shared kill gold");
        Assert.True(ally.Xp > 0, "nearby ally should earn shared kill xp");
    }

    [Fact]
    public void Simulation_TowerKill_GrantsRewardToAttacker()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        var tower = sim.Entities.OfType<TowerState>().First(t => t.Team == 1);
        tower.Position = player.Position + new SimVec(1, 0);
        tower.Hp = 10f;
        var goldStart = player.Gold;

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack(tower.Id), null);
        for (var i = 0; i < 30 * 10; i++)
        {
            sim.Tick(1f / 30f);
            if (tower.IsDead) break;
        }

        Assert.True(tower.IsDead, "tower should die");
        Assert.True(player.Gold >= goldStart + 150, $"tower kill should grant 150 gold, got {player.Gold - goldStart}");
    }

    [Fact]
    public void Simulation_JungleCamps_SpawnNeutralMonsters()
    {
        var sim = CreateSim(LoadContent());
        var monsters = sim.Entities.OfType<MonsterState>().ToList();

        Assert.NotEmpty(monsters);
        Assert.All(monsters, m => Assert.Equal(2, m.Team));
        Assert.Contains(monsters, m => m.CampId.Contains("wolves"));
    }

    [Fact]
    public void Simulation_MonsterKill_GrantsGoldAndXp()
    {
        var sim = CreateSim(LoadContent());
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        var monster = sim.Entities.OfType<MonsterState>().First();
        player.Position = monster.CampAnchor + new SimVec(1, 0);
        monster.Hp = 5f;
        var goldStart = player.Gold;

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack(monster.Id), null);
        for (var i = 0; i < 30 * 10; i++)
        {
            sim.Tick(1f / 30f);
            if (monster.IsDead) break;
        }

        Assert.True(monster.IsDead, "monster should die");
        Assert.True(player.Gold > goldStart, "monster kill should grant gold");
        Assert.True(player.Xp > 0, "monster kill should grant xp");
    }

    [Fact]
    public void Simulation_JungleCamp_RespawnsAfterInterval()
    {
        var sim = CreateSim(LoadContent());
        var camp = sim.Entities.OfType<MonsterState>().First();
        var campId = camp.CampId;
        var originalIds = sim.Entities.OfType<MonsterState>().Where(m => m.CampId == campId).Select(m => m.Id).ToHashSet();

        foreach (var m in sim.Entities.OfType<MonsterState>().Where(m => m.CampId == campId))
        {
            m.Hp = 0f;
            m.IsDead = true;
        }

        var respawnInterval = FindRespawnInterval(campId);
        for (var i = 0; i < (int)(respawnInterval * 30) + 30; i++) sim.Tick(1f / 30f);

        var respawned = sim.Entities.OfType<MonsterState>().Where(m => m.CampId == campId && !m.IsDead).Select(m => m.Id).ToList();
        Assert.NotEmpty(respawned);
        Assert.DoesNotContain(respawned, id => originalIds.Contains(id));
    }

    private static float FindRespawnInterval(string campId)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(FindContentRoot() + "/examples/camp_wolves_v1.json"));
        if (doc.RootElement.TryGetProperty("respawnInterval", out var ri)) return ri.GetSingle();
        using var doc2 = System.Text.Json.JsonDocument.Parse(File.ReadAllText(FindContentRoot() + "/examples/camp_gromp_v1.json"));
        return doc2.RootElement.TryGetProperty("respawnInterval", out var ri2) ? ri2.GetSingle() : 90f;
    }

    [Fact]
    public void Simulation_Monster_LeashesBackWhenChasedOut()
    {
        var sim = CreateSim(LoadContent());
        var monster = sim.Entities.OfType<MonsterState>().First();
        var player = sim.AddPlayer("p1", "alice", 0, "hero_fire_mage")!;
        var anchor = monster.CampAnchor;
        player.Position = anchor;

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack(monster.Id), null);
        var attacked = false;
        for (var i = 0; i < 30 * 2; i++)
        {
            sim.Tick(1f / 30f);
            if (monster.Hp < monster.MaxHp) attacked = true;
        }
        Assert.True(attacked, "monster should aggro and attack the player");

        // Drag the player far away and cancel their chase so the monster exceeds its leash range.
        player.Position = anchor + new SimVec(30, 30);
        player.TargetId = null;
        player.PendingMove = null;
        for (var i = 0; i < 30 * 20; i++) sim.Tick(1f / 30f);

        Assert.Equal(anchor.X, monster.Position.X, 1f);
        Assert.Equal(anchor.Z, monster.Position.Z, 1f);
        Assert.Equal(monster.MaxHp, monster.Hp);
    }

    [Fact]
    public void Simulation_Bot_BuysItemWithGold()
    {
        var sim = CreateSim(LoadContent());
        var bot = sim.AddBot("b1", "rex", 0)!;
        bot.Gold = 700;

        sim.BotBuyUpgrade(bot);

        Assert.NotEmpty(bot.Inventory);
        Assert.True(bot.Gold < 700, "bot should spend gold on an item");
        Assert.True(bot.Attack > 0f || bot.Armor > 0f, "item stats should apply");
    }

    [Fact]
    public void Simulation_Bot_BuysRecipeFromOwnedComponents()
    {
        var sim = CreateSim(LoadContent());
        var bot = sim.AddBot("b1", "rex", 0)!;
        bot.Gold = 5000;
        sim.ApplyIntent("b1", 1, null, null, null, new IntentBuy("item_long_sword"));
        sim.ApplyIntent("b1", 2, null, null, null, new IntentBuy("item_cloth_armor"));

        sim.BotBuyUpgrade(bot);

        Assert.Contains("item_warblade", bot.Inventory);
        Assert.DoesNotContain("item_long_sword", bot.Inventory);
        Assert.DoesNotContain("item_cloth_armor", bot.Inventory);
    }

    [Fact]
    public void Simulation_Bot_SpendsAbilityPointsOnLevelUp()
    {
        var sim = CreateSim(LoadContent());
        var bot = sim.AddBot("b1", "rex", 0, "hero_fire_mage")!;
        bot.AbilityPoints = 2;
        bot.IsDead = false;

        for (var i = 0; i < 30 * 3; i++) sim.Tick(1f / 30f);

        Assert.Equal(0, bot.AbilityPoints);
        Assert.True(bot.GetRank("q") >= 2, "bot should rank up Q with its ability points");
    }

    [Fact]
    public void Simulation_HeroSpawn_ComesFromMap()
    {
        var sim = CreateSim(LoadContent());
        var blue = sim.AddPlayer("p1", "alice", 0)!;
        var red = sim.AddPlayer("p2", "bob", 1)!;

        // map_classic_3_lane heroSpawnPoints: team0 = -22,-22 ; team1 = 22,22
        Assert.Equal(-22f, blue.Position.X, 0.1f);
        Assert.Equal(-22f, blue.Position.Z, 0.1f);
        Assert.Equal(22f, red.Position.X, 0.1f);
        Assert.Equal(22f, red.Position.Z, 0.1f);
    }

    [Fact]
    public void Simulation_Respawn_UsesMapSpawn()
    {
        var sim = CreateSim(LoadContent());
        var blue = sim.AddPlayer("p1", "alice", 0)!;
        var red = sim.AddPlayer("p2", "bob", 1)!;
        red.Position = blue.Position + new SimVec(1, 0);

        sim.ApplyIntent("p1", 1, null, null, new IntentAttack("p2"), null);
        for (var i = 0; i < 30 * 60; i++)
        {
            sim.Tick(1f / 30f);
            if (red.IsDead) break;
        }
        Assert.True(red.IsDead, "red should die");

        for (var i = 0; i < 30 * 20; i++) sim.Tick(1f / 30f);
        Assert.False(red.IsDead, "red should respawn");
        Assert.Equal(22f, red.Position.X, 0.1f);
        Assert.Equal(22f, red.Position.Z, 0.1f);
    }

    [Fact]
    public void Simulation_MapSize_ParsedFromDsl()
    {
        var content = LoadContent();
        var map = content.Maps.Values.First();
        Assert.NotNull(map.MapSize);
        Assert.Equal(56, map.MapSize!.Width);
        Assert.Equal(56, map.MapSize.Depth);
        Assert.Equal(2, map.HeroSpawnPoints!.Count);
    }

    [Fact]
    public void V2Map_ParsesBoundsRegionsObjectivesChunks()
    {
        var content = LoadContent();
        var map = content.Maps.GetValueOrDefault("map_classic_3_lane_v2");
        Assert.NotNull(map);
        Assert.Equal("2.0", map!.SchemaVersion);

        // Map size -> map half derived at 150m => 75.
        Assert.Equal(150, map.MapSize!.Width);
        Assert.Equal(150, map.MapSize.Depth);

        // Bounds
        Assert.NotNull(map.Bounds);
        Assert.NotNull(map.Bounds!.World);
        Assert.Equal(-75, map.Bounds.World!.MinX);
        Assert.Equal(75, map.Bounds.World.MaxX);
        Assert.NotNull(map.Bounds.Camera);
        Assert.Equal(40, map.Bounds.Camera!.FollowHeight);

        // Regions (lanes + objectives)
        Assert.NotNull(map.Regions);
        Assert.Equal(3, map.Regions!.Lanes!.Count);
        Assert.NotNull(map.Regions.Lanes["top"]);
        Assert.True(map.Regions.Lanes["top"]!.Width > 0);
        Assert.Equal(3, map.Regions.Objectives!.Count);

        // Chunk assets
        Assert.NotNull(map.ChunkAssets);
        Assert.True(map.ChunkAssets!.ContainsKey("base_chunk"));
    }

    [Fact]
    public void V2Map_DerivesMapHalfFromSize()
    {
        var content = LoadContent();
        var sim = new MatchSimulation(content, "map_classic_3_lane_v2");
        Assert.Equal(75f, sim.MapHalf);

        // Spawn from v2 heroSpawnPoints: team0 = -64,-64
        var blue = sim.AddPlayer("v1p", "x", 0)!;
        Assert.Equal(-64f, blue.Position.X, 0.1f);
        Assert.Equal(-64f, blue.Position.Z, 0.1f);
    }

    [Fact]
    public void V2Map_ParsesChunks()
    {
        var content = LoadContent();
        var map = content.Maps.GetValueOrDefault("map_classic_3_lane_v2");
        Assert.NotNull(map);
        Assert.NotNull(map!.Chunks);
        Assert.Equal(30.0, map.Chunks!.GridSize);
        Assert.True(map.Chunks.Chunks!.Count >= 3);

        var first = map.Chunks.Chunks![0];
        Assert.Equal("c_0_0", first.Id);
        Assert.Equal(0, first.GridX);
        Assert.Equal(-60, first.Origin!.X);
        Assert.Equal(-60, first.Origin.Z);
        Assert.Equal("base_chunk", first.RegionType);
        Assert.Contains("e", first.Neighbors!);
    }
}
