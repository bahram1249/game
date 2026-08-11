# moba-game-client

Godot 4.x / GDScript client for the 5v5 MOBA. Android first, iOS-ready.

Status: **Phase 1→2 scaffold** — offline vertical slice with data-driven combat:
one hero (fire mage) with exactly Q/W/E/R loaded from the shared DSL, movement,
basic attack vs a training dummy, cooldowns, mana costs, AoE/line/projectile
abilities, damage/status effects, respawn, and a minimal HUD.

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
  ui/hud.tscn          HUD: HP/mana bars, Q/W/E/R cooldown buttons
scripts/
  core/unit.gd         base unit: stats, health/mana, damage calc, statuses
  core/health_bar.gd   3D billboard health bar
  core/ability_system.gd  data-driven casting: targeting, cooldowns, effects, projectiles
  core/main.gd         scene controller: world blockout, hero/dummy spawn, click/input
  core/moba_camera.gd  top-down follow camera
  entities/hero.gd     player hero, stats+abilities from Content DSL
  entities/dummy.gd    training dummy: damage, death, respawn
  ui/hud.gd            HUD logic
tests/
  combat_smoke_test.gd headless combat test (12 assertions)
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

Abilities come entirely from `content/examples/ability_*.json`. Change cooldowns,
costs, ranges or effects there and re-run — no engine code changes.

## Tests

```
godot --headless --path moba-game-client --script res://tests/combat_smoke_test.gd
```

Prints PASS/FAIL per assertion and exits 0/1.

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
- Phase 2: combat (in progress) — 4 abilities, resources, cooldowns, damage, death/respawn, UI
- Phase 3: MOBA — minions, lanes, towers, base, gold/XP, shop/items
- Phase 4: multiplayer — connect to server, send intent, interpolate snapshots
- Phase 6: mobile — LOD, texture/draw-call and network optimization, profiling
