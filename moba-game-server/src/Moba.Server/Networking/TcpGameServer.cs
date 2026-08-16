using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Moba.Server.Content;
using Moba.Server.Simulation;

namespace Moba.Server.Networking;

public sealed class TcpGameServer : IDisposable
{
    public const int DefaultPort = 7777;
    public const int FullSnapshotInterval = 30;
    private readonly TcpListener _listener;
    private readonly ConcurrentDictionary<string, ClientConnection> _connections = new();
    private readonly MatchSimulation _sim;
    private readonly ContentRegistry _content;
    private CancellationTokenSource _cts = new();
    private int _joinSeq;
    private long _broadcastCount;

    public TcpGameServer(MatchSimulation sim, ContentRegistry content, int port = DefaultPort)
    {
        _sim = sim;
        _content = content;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public int LocalPort => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public int ConnectionCount => _connections.Count;

    public void Start()
    {
        _listener.Start();
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => AcceptLoop(_cts.Token));
    }

    private async Task AcceptLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(token);
                _ = Task.Run(() => HandleClient(client, token));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (SocketException)
            {
                return;
            }
        }
    }

    private async Task HandleClient(TcpClient client, CancellationToken token)
    {
        var stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        string? playerId = null;

        try
        {
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null) break;
                if (string.IsNullOrWhiteSpace(line)) continue;

                var msg = Protocol.ParseClient(line);
                switch (msg.Kind)
                {
                    case ClientMessageKind.Join:
                        if (playerId is null)
                        {
                            playerId = $"p{++_joinSeq}";
                            var player = _sim.AddPlayer(playerId, msg.Join!.Name, msg.Join.Team, msg.Join.HeroId);
                            if (player is null)
                            {
                                await writer.WriteLineAsync(Protocol.SerializeError("team is full"));
                                playerId = null;
                                continue;
                            }
                            _connections[playerId] = new ClientConnection(playerId, client, writer);
                            await writer.WriteLineAsync(Protocol.SerializeWelcome(new WelcomeMessage(playerId, player.HeroId, GameLoop.DefaultTickRate, player.Team)));                        }
                        break;
                    case ClientMessageKind.Intent:
                        if (playerId is not null)
                        {
                            var intent = msg.Intent!;
                            _sim.ApplyIntent(playerId, intent.Seq, intent.Move, intent.Cast, intent.Attack, intent.Buy);
                        }
                        break;
                    default:
                        await writer.WriteLineAsync(Protocol.SerializeError("unknown message type"));
                        break;
                }
            }
        }
        catch (Exception)
        {
            // connection dropped
        }
        finally
        {
            if (playerId is not null)
            {
                _connections.TryRemove(playerId, out _);
            }
            client.Dispose();
        }
    }

    public void BroadcastSnapshot(long tick)
    {
        var allEntities = BuildEntityList();
        _broadcastCount++;
        var forceFull = _broadcastCount % FullSnapshotInterval == 0;

        foreach (var conn in _connections.Values)
        {
            try
            {
                var snapshot = BuildSnapshot(tick, conn, allEntities, forceFull);
                conn.Writer.WriteLine(snapshot);
            }
            catch (Exception)
            {
                // drop dead connection; cleanup on next read
            }
        }
    }

    private List<EntitySnapshot> BuildEntityList()
    {
        return _sim.Entities
            .Select(e => new EntitySnapshot(
                e.Id, e.Type,
                _sim.GetPlayer(e.Id)?.HeroId ?? "",
                e.Faction, e.Team,
                e.Position.X, e.Position.Z,
                e.Hp, e.MaxHp,
                _sim.GetPlayer(e.Id)?.Mana ?? 0f,
                _sim.GetPlayer(e.Id)?.MaxMana ?? 0f,
                _sim.GetPlayer(e.Id)?.Level ?? 0,
                _sim.GetPlayer(e.Id)?.Kills ?? 0,
                _sim.GetPlayer(e.Id)?.Deaths ?? 0))
            .ToList();
    }

    private string BuildSnapshot(long tick, ClientConnection conn, List<EntitySnapshot> allEntities, bool forceFull)
    {
        var isFull = forceFull || conn.LastSent.Count == 0;
        var current = allEntities.ToDictionary(e => e.Id);

        if (isFull)
        {
            conn.LastSent = current;
            return Protocol.SerializeSnapshot(new SnapshotMessage(tick, 0, 0, 0, _sim.VictoryTeam, _sim.VictoryReason ?? "", true, _sim.MatchTimeRemaining, allEntities, Array.Empty<string>()));
        }

        var delta = new List<EntitySnapshot>();
        var removed = new List<string>();

        foreach (var kv in current)
        {
            if (conn.LastSent.TryGetValue(kv.Key, out var prev))
            {
                if (EntityChanged(prev, kv.Value))
                {
                    delta.Add(kv.Value);
                }
            }
            else
            {
                delta.Add(kv.Value);
            }
        }

        foreach (var prevId in conn.LastSent.Keys)
        {
            if (!current.ContainsKey(prevId))
            {
                removed.Add(prevId);
            }
        }

        conn.LastSent = current;
        return Protocol.SerializeSnapshot(new SnapshotMessage(tick, 0, 0, 0, _sim.VictoryTeam, _sim.VictoryReason ?? "", false, _sim.MatchTimeRemaining, delta, removed));
    }

    private static bool EntityChanged(EntitySnapshot a, EntitySnapshot b)
    {
        return a.X != b.X || a.Z != b.Z || a.Hp != b.Hp || a.MaxHp != b.MaxHp
            || a.Mana != b.Mana || a.MaxMana != b.MaxMana || a.Level != b.Level;
    }

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
        foreach (var conn in _connections.Values)
        {
            conn.Client.Dispose();
        }
        _connections.Clear();
    }

    private sealed class ClientConnection
    {
        public ClientConnection(string playerId, TcpClient client, StreamWriter writer)
        {
            PlayerId = playerId;
            Client = client;
            Writer = writer;
            LastSent = new Dictionary<string, EntitySnapshot>();
        }

        public string PlayerId { get; }
        public TcpClient Client { get; }
        public StreamWriter Writer { get; }
        public Dictionary<string, EntitySnapshot> LastSent { get; set; }
    }
}
