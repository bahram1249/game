# Monitoring

Track server tick health, latency, disconnects, simulation errors, memory, CPU and
client crash/performance metrics.

## Server

- Tick log: every 10s `[SIM] tick N @ 30hz players=X entities=Y victory=Z`
- Validation failures exit non-zero at startup
- See `docs/operations/monitoring` additions as infra matures

## Client profiler

Run the client with `--profile` to overlay live metrics (top-left):

- FPS (green ≥ 30, red below)
- total draw calls per frame
- static memory
- online mode: net bytes up/down

```
godot --path moba-game-client -- --profile                      # offline
godot --path moba-game-client -- --online --port=7777 --profile  # online
```

The overlay is `scripts/ui/profiler_overlay.gd` (reads the `Performance` singleton
and the client's `bytes_sent`/`bytes_received` counters).

## Network

Delta snapshots (`full:false` + `removed[]`) cut steady-state snapshot bytes by
~98% compared to full snapshots. The `welcome` count, `snapshot` tick, and
`entities` length in the headless online test give a quick bandwidth signal.

## Infra health

`infra/docker-compose.yml` provisions Postgres + Redis + the game server. The
server image runs `dotnet Moba.Server.dll --port 7777 [--bots N]` and logs:

- `[NET] listening on 0.0.0.0:PORT`
- `[SIM] tick N @ 30hz players=X entities=Y victory=Z` every ~10s
- `[BOT] <id> (<hero>) team <n>` for each bot

Postgres (`pg_isready`) and Redis (`redis-cli ping`) have healthchecks so the game
server only starts after they are healthy. On this dev machine port 6379 may already
be taken by the Docker embedded DNS; use `docker-compose -p moba` or remap ports.

## Mobile

Android export preset exists (`moba-game-client/export_presets.cfg`). Profile on a
real device; watch FPS, draw calls, memory (see profiler), then tune texture sizes,
LOD distances and shadow resolution (`project.godot` `[rendering]`).

