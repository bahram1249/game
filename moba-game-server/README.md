# moba-game-server

Authoritative dedicated game server for the 5v5 MOBA. C# / .NET 10.

Runs the full MOBA simulation (5 heroes 5v5, minions, towers, bases, gold/XP, shop,
abilities with status effects, victory) at 30hz and serves it to clients over TCP
with JSON-line snapshots.

## Layout

```
src/Moba.Server/
  Content/          DSL content models, loader, validator
  Simulation/       authoritative match simulation (SimVec, PlayerState, SimEntities, MatchSimulation, GameLoop)
  Networking/       protocol (JSON line messages), TcpGameServer
  Program.cs        load + validate content, start server, run tick loop
tests/Moba.Server.Tests/
  ContentLoaderTests.cs   content pipeline
  NetworkingTests.cs      protocol, simulation, TCP integration (19 tests)
```

Content is read from the shared `content/` directory at the repository root
(it anchors on `content/style/STYLE_BIBLE_V1.json`), matching `moba-content`.

## Build / Test

```
dotnet build Moba.slnx
dotnet test Moba.slnx
```

## Run

```
dotnet run --project src/Moba.Server --port 7777
```

Exits non-zero if content validation fails. Listens on `0.0.0.0:7777`, logs every
~10s (players, entities, victory).

## Protocol

TCP, one JSON message per line. Client → server: `join`, `intent` (move/cast/attack/
buy). Server → client: `welcome`, `snapshot`, `error`. Snapshots are **delta**:
the first one is `full:true`, then only changed/new entities plus a `removed[]` list,
with a full resync every 30 broadcasts (~98% less steady-state bytes). Full contract:
`docs/networking/protocol.md`.

## Authoritative model

The client sends intent only (`move`, `cast`, `attack`, `buy`). Damage, gold, XP,
cooldowns, item ownership, kills, tower damage and victory are computed here and
never trusted from the client. Teams are capped at 5 with distinct hero assignment;
the `join` message may request a `heroId`. See `docs/networking/*`.

## Docker

Build from the repository root so the shared `content/` directory is available:

```
docker build -f moba-game-server/Dockerfile -t moba-server .
docker run -p 7777:7777 moba-server
```

Full stack (Postgres + Redis + game server):

```
docker compose -f infra/docker-compose.yml up -d
```

Container bundles `content/` under `/app/content`. Bots: `--bots N` fills each team.

## Roadmap (next)

- hero death/respawn and full basic-attack parity with client
- binary framing or WebSocket transport for mobile
- rooms/matchmaking, persistence (PostgreSQL), Redis coordination
- anti-cheat validation hardening
