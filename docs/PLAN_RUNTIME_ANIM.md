# Runtime Animation + Per-Map Positioning Work Plan

## Status: ALL STEPS COMPLETE (2026-08-17)

| # | Item | Result |
|---|------|--------|
| 1 | Runtime animation controller | `AnimationController` plays the 13-semantic-animation contract from generated GLBs: idle/walk/run by speed, rotate-to-face movement & target, basic_attack/hit/death/ability triggers. Wired into Hero + Minion + AbilitySystem. `animation_test.gd` (17 asserts) verifies all. |
| 2 | Procedural ability/projectile + map assets | `abilities.py` builds projectile/area/shield visuals from the existing ability DSL (targeting + effects + damageType). 20/20 abilities generate+validate. Map props (rock/tree/bush/pillar) generate+validate. |
| 3 | Per-map positioning DSL + server | Map DSL gains `mapSize` + `heroSpawnPoints` (per team). Server `TeamSpawn()` reads heroSpawnPoints → spawnPoints → classic corners; bases come from spawnPoints. Validator checks spawn/tower/camp/hero-spawn integrity. 4 new tests (60 total). |
| 4 | Client per-map positions | `_hero_spawn_for_team()` reads heroSpawnPoints → spawnPoints → fallback. Bases/towers already data-driven from map. |
| 5 | Docs + full suite + e2e | all suites green (below). |

## Test totals
- Server: 60/60 (4 new positioning + validator).
- Tools: 16/16.
- Client: combat smoke + animation (17 asserts) all pass.
- Online e2e: passes with bots.

## How animation works now
- Generated GLBs carry an AnimationPlayer with semantic names (idle/walk/run/
  move_backward/strafe_L/R/basic_attack/hit/death/q/w/e/r).
- `AnimationController` (scripts/core/animation_controller.gd) finds it, plays
  idle/walk/run from horizontal velocity, rotates the model toward movement or
  target, and exposes play_basic_attack/hit/death/ability(slot).
- Hero + Minion call it each physics frame; AbilitySystem triggers q/w/e/r.

## Per-map positioning contract
```json
"mapSize": { "width": 56, "depth": 56, "unit": "meters" },
"heroSpawnPoints": { "0": "-22,-22", "1": "22,22" },
"gameplay": {
  "spawnPoints": ["team_blue_base:-24,-24", "team_red_base:24,24"],
  "towerSockets": ["top_outer_blue:-16,-16", ...],
  "jungleSpawns": ["camp_wolves_v1:top_jungle_blue:-8,-8:blue", ...],
  "lanePaths": [...]
}
```
Resolution order for a team's hero spawn: heroSpawnPoints[team] → spawnPoints
matching team → classic corner fallback. Every position is per-map, so adding a
second map is content-only.
