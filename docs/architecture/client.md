# Client Architecture

Godot owns input, camera, rendering, animation, VFX, audio and UI. It does not own
authoritative game truth — the server does. The current build is the offline
vertical slice (Phase 1→2) that exercises the combat systems locally.

## Scene graph

`scenes/main.tscn` (Node3D) is the root. `scripts/core/main.gd` builds the world at
runtime: ground blockout, lane markers, the hero, a training dummy, the ability
system and the HUD. The `Camera3D` follows the hero from a fixed top-down angle.

## Data flow

```
res://content/*.json  ->  Content autoload (content_loader.gd)  ->  Dictionaries
        |                       by type: heroes/abilities/items/...
        v
  Hero (hero_fire_mage)  --abilities[4]-->  AbilitySystem.cast(hero, slot, target)
        |                       |
  stats/health/mana            validate cooldown + resource + targeting
        |                       + apply effects (damage, slow, stun, burn)
        v
  Unit.take_damage()  ->  health bar update  ->  die()/respawn()
```

## Components

- `scripts/core/unit.gd` — `Unit` base: stats, health/mana, armor/magic-resist
  damage calculation, status effects (slow/root/stun/burn), death.
- `scripts/entities/hero.gd` — `Hero` (CharacterBody3D): pulls stats + 4 ability ids
  from the DSL, movement, basic attack vs a target, exposes `get_ability_definition`.
- `scripts/entities/dummy.gd` — `Dummy`: takes damage, dies at 0, respawns.
- `scripts/core/ability_system.gd` — `AbilitySystem`: data-driven casting. Cooldowns
  and mana are enforced here. Targeting supports self/ground/unit/line/projectile;
  effects (damage type, base, scaling, duration) come from the ability JSON.
- `scripts/core/health_bar.gd` — 3D billboard HP bar.
- `scripts/ui/hud.gd` + `scenes/ui/hud.tscn` — HP/mana bars, Q/W/E/R cooldown buttons.

## Authoritative boundary

Everything the client does today is local presentation/intent. When networking lands,
movement input, ability casts, and basic attacks are sent as intent messages; the
server recomputes damage, resources, cooldowns and victory and broadcasts snapshots.
Never trust client-computed damage/gold/XP/cooldowns.

See `docs/networking/authoritative-model.md`.
