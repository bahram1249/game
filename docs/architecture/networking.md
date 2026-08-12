# Networking Architecture

TCP + newline-delimited JSON. The server is authoritative; the client renders.

## Message flow

```
Client                                Server
  |  {"type":"join","name":..,"team":0}  |
  |------------------------------------->|  MatchSimulation.AddPlayer
  |  {"type":"welcome",playerId,heroId..}|<- assigns hero, spawn point
  |<-------------------------------------|
  |  {"type":"intent","seq":N,"move":..} |  ApplyIntent (validates seq)
  |------------------------------------->|
  |          ...snapshots every 10 ticks  |
  |<-------------------------------------|  BroadcastSnapshot
```

## Server

- `TcpGameServer` accepts connections; each gets a `StreamReader`/`StreamWriter`
  for one-message-per-line JSON.
- `MatchSimulation` is the single authoritative state; intents from all clients are
  applied between ticks.
- Snapshots carry every entity (heroes, minions, towers, bases) + player economy and
  victory.

## Client

- `GameClient` (StreamPeerTCP) buffers bytes, splits on newlines, emits
  `welcome_received` / `snapshot_received`.
- `SnapshotRenderer` spawns/updates/removes nodes to mirror the server's entity list.
- Input is sent as intents; positions/hp/gold come only from snapshots.

## Anti-cheat

Client never sends damage, gold, XP, cooldowns, kills or victory. `ApplyIntent` is the
only mutation path and enforces gold/inventory/seq checks. See
`authoritative-model.md`.

## Roadmap

- deltas + interpolation for smoother movement
- binary framing or WebSocket transport for mobile
- rooms/matchmaking and auth
