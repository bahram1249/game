# Client Architecture

Godot owns input, camera, rendering, animation, VFX, audio and UI. It does not own
authoritative game truth — the server does. The current build is the offline
vertical slice (Phase 1→3) that exercises the combat and MOBA systems locally.

## Scene graph

`scenes/main.tscn` (Node3D) is the root. `scripts/core/main.gd` builds the world at
runtime: ground blockout, lane markers, towers/bases from the map DSL, the hero, the
minion spawner, the ability system, the match controller and the HUD. The `Camera3D`
follows the hero from a fixed top-down angle.

## Data flow

```
res://content/*.json  ->  Content autoload (content_loader.gd)  ->  Dictionaries
        |                       by type: heroes/abilities/items/minions/towers/maps/waves
        v
  map DSL  ->  main.gd: towers + bases + lane paths
  wave DSL ->  MinionSpawner -> Minion (lane navigation, combat)
  Hero     ->  AbilitySystem.cast(hero, slot, target)
        |                       (cooldown + resource + targeting + effects)
        v
  kill -> MatchController (gold/XP) -> shop/buy -> hero stats
  base destroyed -> victory
```

## Components

- `scripts/core/unit.gd` — `Unit` base: stats, health/mana, armor/magic-resist damage
  calc, status effects (slow/root/stun/burn), death.
- `scripts/entities/hero.gd` — `Hero`: pulls stats + 4 ability ids from the DSL,
  movement, basic attack, item stat application.
- `scripts/entities/minion.gd` — `Minion`: data-driven, lane path navigation, nearest-
  enemy targeting, wave scaling, gold/XP reward on death.
- `scripts/core/animation_controller.gd` — `AnimationController`: plays the semantic
  animation contract (idle/walk/run/basic_attack/hit/death/q/w/e/r) from generated
  GLBs, rotates the model toward movement/target. Wired into Hero + Minion + AbilitySystem.
- `scripts/entities/tower.gd` — `Tower`: data-driven, deterministic target rules
  (minions first, nearest, never towers), auto-attack, destroy.
- `scripts/entities/base.gd` — `Base`: team base, destruction → victory.
- `scripts/core/ability_system.gd` — data-driven casting (self/ground/unit/line/
  projectile) with cooldowns, mana, effects.
- `scripts/core/minion_spawner.gd` — wave timeline, per-lane composition + scaling.
- `scripts/core/match_controller.gd` — gold/XP, leveling, inventory, buy/sell, victory.
- `scripts/ui/hud.gd` + `scenes/ui/hud.tscn` — HP/mana bars, cooldowns, gold/XP,
  inventory, shop panel, victory banner.
- `scripts/core/health_bar.gd` — 3D billboard HP bar.

## Authoritative boundary

Everything the client does today is local presentation/intent. When networking lands,
movement input, ability casts, and basic attacks are sent as intent; the server
recomputes damage, resources, cooldowns, economy and victory and broadcasts snapshots.
Never trust client-computed damage/gold/XP/cooldowns.

See `docs/networking/authoritative-model.md`.
