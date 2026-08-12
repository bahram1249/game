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
    private readonly TcpListener _listener;
    private readonly ConcurrentDictionary<string, ClientConnection> _connections = new();
    private readonly MatchSimulation _sim;
    private readonly ContentRegistry _content;
    private CancellationTokenSource _cts = new();
    private int _joinSeq;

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
                            await writer.WriteLineAsync(Protocol.SerializeWelcome(new WelcomeMessage(playerId, player.HeroId, GameLoop.DefaultTickRate, player.Team)));
                        }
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
        var entities = new List<EntitySnapshot>(_sim.Entities.Count);
        foreach (var e in _sim.Entities)
        {
            var player = _sim.GetPlayer(e.Id);
            entities.Add(new EntitySnapshot(
                e.Id, e.Type,
                player?.HeroId ?? "",
                e.Faction, e.Team,
                e.Position.X, e.Position.Z,
                e.Hp, e.MaxHp,
                player?.Mana ?? 0f, player?.MaxMana ?? 0f,
                player?.Level ?? 0));
        }

        var snapshot = Protocol.SerializeSnapshot(new SnapshotMessage(tick, 0, 0, 0, _sim.VictoryTeam, entities));
        foreach (var conn in _connections.Values)
        {
            try
            {
                conn.Writer.WriteLine(snapshot);
            }
            catch (Exception)
            {
                // drop dead connection; cleanup on next read
            }
        }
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

    private sealed record ClientConnection(string PlayerId, TcpClient Client, StreamWriter Writer);
}
