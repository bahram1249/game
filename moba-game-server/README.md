# moba-game-server

Authoritative dedicated game server for the 5v5 MOBA. C# / .NET 10.

This is the bootstrap scaffold. It does not yet simulate combat or multiplayer; it
establishes the content pipeline and authoritative host contract.

## Layout

```
src/Moba.Server/
  Content/          DSL content models, loader, validator
  Simulation/       fixed-timestep authoritative loop skeleton
  Program.cs        entry point: load + validate content, run tick loop
tests/Moba.Server.Tests/
  ContentLoaderTests.cs
```

Content is read from the shared `content/` directory at the repository root
(it anchors on `content/style/STYLE_BIBLE_V1.json`), matching `moba-content`.

## Build

```
dotnet build Moba.slnx
```

## Test

```
dotnet test Moba.slnx
```

## Run

```
dotnet run --project src/Moba.Server
```

Exits non-zero if content validation fails, otherwise runs a short tick loop.

## Authoritative model

The client sends intent only (`move`, `cast_ability`, `attack`, `buy_item`).
Damage, gold, XP, cooldowns, item ownership, kills, tower damage and victory are
computed here and never trusted from the client. See `docs/networking/*`.

## Docker

Build from the repository root so the shared `content/` directory is available:

```
docker build -f moba-game-server/Dockerfile -t moba-server .
```

Container bundles `content/` under `/app/content`.

## Roadmap (next)

- networking: accept intent messages, broadcast snapshots/deltas
- simulation: health/resources, basic attacks, abilities/effects
- MOBA: minion waves, lanes, towers, shop/items, gold/XP, victory
