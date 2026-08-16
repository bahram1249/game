# moba-game-client

Godot 4.x / GDScript client for the 5v5 MOBA. Android first, iOS-ready.

Status: **Phase 1→6 scaffold** — offline vertical slice + authoritative multiplayer +
5-hero roster + mobile optimizations. Offline: choose any of **5 heroes**
(mage/tank/fighter/assassin/marksman) each with exactly Q/W/E/R loaded from the
shared DSL, movement, basic attack, cooldowns/mana, AoE/line/projectile abilities,
plus minions in waves on three lanes, towers, bases, gold/XP, shop/items.
**Online: TCP to the dedicated server with delta snapshots (~98% less bandwidth),
input intents, snapshot rendering, 5v5 hero assignment. Mobile: profiler overlay,
distance culling, Android export preset.**

## Requirements

- Godot 4.7+ (tested with 4.7.1 stable)
- Offline slice needs no server. Online mode needs `moba-game-server` running on
  port 7777.

## Placeholder assets

The client renders CC0 placeholder GLBs (Khronos glTF-Sample-Assets) for heroes,
minions and towers so the game is fully visible before Meshy assets exist. See
`docs/art/asset-contract.md` and `content/assets/manifest.json`. `scripts/core/
model_loader.gd` loads the DSL `assets/...` path with a primitive fallback.

## Layout

```
project.godot          Godot 4.7 project, Mobile renderer
autoload/
  content_loader.gd    loads shared DSL JSON from res://content (autoload "Content")
content/               copy of the shared DSL (examples + style)
scenes/
  main.tscn            main scene: camera + main.gd controller
  ui/hud.tscn          HUD: HP/mana bars, Q/W/E/R cooldowns, gold/XP, inventory, shop
scripts/
  core/unit.gd         base unit: stats, health/mana, damage calc, statuses
  core/health_bar.gd   3D billboard health bar
  core/ability_system.gd  data-driven casting: targeting, cooldowns, effects, projectiles
  core/main.gd         scene controller: world, lanes, towers/bases, spawner, economy, input
  core/moba_camera.gd  top-down follow camera
  core/match_controller.gd  gold/XP economy, item inventory/buy/sell, victory
  core/minion_spawner.gd    wave config: spawn time, interval, per-lane composition, scaling
  entities/hero.gd     player hero, stats+abilities from Content DSL
  entities/dummy.gd    training dummy: damage, death, respawn
  entities/minion.gd   melee/ranged/siege minion: lane navigation, attacks, rewards
  entities/tower.gd    outer/inner/base tower: deterministic target rules
  entities/base.gd     team base: destruction -> victory
  net/game_client.gd   TCP client: connect, send intents, parse welcome/snapshots
  net/snapshot_renderer.gd  spawn/update/interpolate entities from snapshots (full+delta)
  ui/hud.gd            HUD logic
  ui/profiler_overlay.gd  live FPS/draw-calls/memory/net overlay (--profile)
tests/
  combat_smoke_test.gd headless combat+MOBA test (29 assertions)
  online_client_test.gd headless end-to-end test against a running server
  screenshot.gd        renders a frame to user://screenshot.png for visual check
export_presets.cfg     Android export preset
```

## Run

```
godot --path moba-game-client
```

Controls:
- WASD: move (desktop)
- Left-click unit: basic attack; left-click ground: move
- Q/W/E/R: cast ability (cooldowns on HUD)
- Click ability buttons: cast toward hero facing
- B: open/close shop; buy/sell items with gold
- `--touch`: enable on-screen virtual joystick (left) + touch-friendly ability
  buttons (for Android/mobile); touch drag on joystick moves, tap ability buttons cast

Minions auto-spawn in waves on top/mid/bottom lanes (blue vs red), march along the
map DSL lane paths, and fight towers/bases. Killing a minion grants gold/XP. Destroy
the enemy base to win.

Abilities come entirely from `content/examples/ability_*.json`. Change cooldowns,
costs, ranges or effects there and re-run — no engine code changes. Minion waves are
configured in `content/examples/wave_classic_v1.json`; lane paths and tower sockets
live in `content/examples/map_classic_3_lane.json`.

## Online mode

```
# terminal 1: server
cd moba-game-server && dotnet run --project src/Moba.Server --port 7777

# terminal 2: client
godot --path moba-game-client -- --online --host=127.0.0.1 --port=7777 --hero=hero_fire_mage
```

In online mode the client sends input intents (WASD move, Q/W/E/R cast, B buys the
warblade) and renders the server's authoritative snapshots — the local simulation is
disabled. Start more than one client to see shared state. The server caps teams at 5
and assigns distinct heroes automatically; a requested `--hero=` is honored when free.
Offline hero selection: `godot --path moba-game-client -- --hero=hero_shadow_blade`.
Reconnect logic: `scripts/net/game_client.gd`; rendering: `scripts/net/snapshot_renderer.gd`.

## Profiling / mobile

Add `--profile` to overlay live FPS, draw calls, memory, and (online) network bytes:

```
godot --path moba-game-client -- --online --port=7777 --profile
```

The client targets the Mobile renderer with ETC2/ASTC compression, capped shadow
resolution and no MSAA (`project.godot` `[rendering]`). Snapshot renderer applies
distance culling to minions/towers. `export_presets.cfg` provides the Android preset.

### Android APK

```
# prerequisites: Godot 4.7.1 export templates, JDK, Android SDK (platform 34, build-tools)
cd moba-game-client
godot --headless --path . --export-debug "Android" build/android/moba-game-client.apk
```

Produces a signed debug APK at `build/android/` (git-ignored). The game connects to
the server on port 7777; use `--command_line.extra_args="--online --host=..."` or
wire the host/port for your network. Full instructions: `docs/operations/deployment.md`.

## Tests

Offline smoke:

```
godot --headless --path moba-game-client --script res://tests/combat_smoke_test.gd
```

End-to-end (needs the server running):

```
godot --headless --path moba-game-client --script res://tests/online_client_test.gd -- --host=127.0.0.1 --port=7777
```

Prints PASS/FAIL per assertion and exits 0/1. Offline covers abilities, cooldowns,
projectiles, respawn, minions, towers, economy, shop, victory. Online verifies the
welcome + snapshot round-trip over TCP.

## Content source of truth

`content/` is a copy of the shared `moba-content` directory at the repository root
(`content/examples`, `content/style`). The `Content` autoload recursively loads every
JSON by its `type` field and warns on broken hero→ability references. When editing DSL,
re-sync the copy:

```
# from repository root
rsync -a --delete content/examples/ moba-game-client/content/examples/
rsync -a --delete content/style/ moba-game-client/content/style/
```

See `docs/operations/local-development.md` and `docs/architecture/client.md`.

## Phase roadmap (client side)

- Phase 1: offline slice (done) — blockout, camera, one hero, movement, basic attack
- Phase 2: combat (done) — 4 abilities, resources, cooldowns, damage, death/respawn, UI
- Phase 3: MOBA (done) — minions, lanes, towers, base, gold/XP, shop/items
- Phase 4: multiplayer (done) — TCP client, intent sending, snapshot rendering
- Phase 5: 5v5 vertical slice (done) — 5 heroes, server-side 5v5 assignment, all abilities
- Phase 6: mobile (done) — delta snapshots, profiler overlay, distance culling, Android preset
- Phase 7: content factory — AI agent, Meshy prompt generator, asset validator, content CLI
