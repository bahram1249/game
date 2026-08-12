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

## Mobile

Android export preset exists (`moba-game-client/export_presets.cfg`). Profile on a
real device; watch FPS, draw calls, memory (see profiler), then tune texture sizes,
LOD distances and shadow resolution (`project.godot` `[rendering]`).
