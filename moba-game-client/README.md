# moba-game-client

Godot 4.x / GDScript client for the 5v5 MOBA. Android first, iOS-ready.

Status: **Phase 1→3 scaffold** — offline vertical slice with data-driven combat and
MOBA systems: one hero (fire mage) with exactly Q/W/E/R loaded from the shared DSL,
movement, basic attack, cooldowns/mana, AoE/line/projectile abilities, plus
**minions (melee/ranged/siege) spawning in waves on three lanes, towers with
deterministic target rules, team bases with victory, gold/XP economy, and a shop
with buyable/sellable items** that modify hero stats.

## Requirements

- Godot 4.7+ (tested with 4.7.1 stable)
- No server required — this is the offline slice. The server is authoritative when
  multiplayer lands.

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
  ui/hud.gd            HUD logic
tests/
  combat_smoke_test.gd headless combat+MOBA test (29 assertions)
  screenshot.gd        renders a frame to user://screenshot.png for visual check
```

## Run

```
godot --path moba-game-client
```

Controls:
- WASD: move
- Left-click unit: basic attack (hero walks into range and attacks)
- Left-click ground: move
- Q/W/E/R: cast ability toward the direction the hero faces (cooldowns on HUD)
- Click ability buttons: cast toward hero facing
- B: open/close shop; buy/sell items with gold (items modify hero stats)

Minions auto-spawn in waves on top/mid/bottom lanes (blue vs red), march along the
map DSL lane paths, and fight towers/bases. Killing a minion grants gold/XP. Destroy
the enemy base to win.

Abilities come entirely from `content/examples/ability_*.json`. Change cooldowns,
costs, ranges or effects there and re-run — no engine code changes. Minion waves are
configured in `content/examples/wave_classic_v1.json`; lane paths and tower sockets
live in `content/examples/map_classic_3_lane.json`.

## Tests

```
godot --headless --path moba-game-client --script res://tests/combat_smoke_test.gd
```

Prints PASS/FAIL per assertion and exits 0/1. Covers abilities, cooldowns, projectiles,
respawn, minion stats/scaling/rewards, tower targeting/damage, gold/XP economy, shop
buy/sell, and victory detection.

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
- Phase 4: multiplayer — connect to server, send intent, interpolate snapshots
- Phase 6: mobile — LOD, texture/draw-call and network optimization, profiling
