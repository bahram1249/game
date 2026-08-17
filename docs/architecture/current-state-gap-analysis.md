# Current-State Gap Analysis

Audit date: 2026-08-17. Author: MOBA_REAL_GAME_DEPTH_UPGRADE agent (Phase 0).

## 1. Map

| Aspect | Current | Gap |
|--------|---------|-----|
| Dimensions | 56×56 m (`MapHalf=28`, world center origin) | Too small for 5v5; target 140–180 m |
| Source | `content/examples/map_classic_3_lane.json` + hardcoded `MapHalf` in `MatchSimulation` | Server ignores DSL `mapSize`; hardcoded bounds |
| Lanes | 3 lane paths, ~48 m long, 6 waypoints each | Short, no boundary/width/brush model |
| Jungle | 6 camps (`jungleSpawns`), conceptual | No walls/choke points/paths spatial model |
| River | Named in `walkableAreas` only | No centerline/width/banks/bridges |
| Bounds | `ClampToMap` hardcodes `MapHalf=28` | Not data-driven; no soft/hard bounds |
| Visual | Single monolithic map GLB (51 meshes) | No chunking; `env GLB` is one scene |
| Navigation | `walkableAreas`/`visionZones` name strings | No walkable/blocked/portal model |

## 2. DSL (content/schemas)

| Type | Current | Gap |
|------|---------|-----|
| Common | `schemaVersion,type,id,contentVersion` | No `tags/description/rules/references/validation` |
| Hero | role, lane, flat stats, abilities, style/template refs, assets | No movement profile, basicAttack struct, targeting, defense struct, death, formal animation contract, visualBindings/sockets |
| Ability | slot,targeting,range/radius,castTime,cooldown,cost,effects | No cast struct, structured targeting (cones/lines), movement (dash/blink/knockback), projectile struct, conditions |
| Minion | type, flat stats, rewards | No movement/combat structs, waveBehavior (formation/push/retreat) |
| Tower | type, flat stats | No combat struct (targetPriority), protection, lane ref, destruction state |
| Item | category, price, stats, passive/active, buildsFrom | No economy struct, explicit buildTree |
| Map | gameplay as arrays-of-strings (`name:x,z`) | No typed nested spatial objects; too compressed |

## 3. Camera (moba_camera.gd)

| Current | Gap |
|---------|-----|
| Static follow (`height=25,distance=12`), lerp to hero | No map-bound clamping — can pan off-world |
| No zoom / pinch | No zoom/pan/dead-zone/edge-pan |
| No soft/hard bounds from map data | Hardcoded height/distance |

## 4. Movement (hero.gd + server)

| Current | Gap |
|---------|-----|
| Direct velocity toward input, `move_and_slide` | No acceleration/deceleration/turn-rate profile |
| Client + server both move (server authoritative) | Collision/pathing radius not data-driven |
| Server clamps to `MapHalf` (hardcoded) | Movement not constrained to navigation/map-bounds data |

## 5. UI/UX

| Current | Gap |
|---------|-----|
| Hero select, HUD (HP/mana/gold/XP/level/inventory/shop), rank buttons, reward toast | No minimap, death overlay, victory/defeat screens beyond banner, ping system, ability-range indicator, targeting indicator, screen-edge pan |
| Touch joystick + touch ability buttons exist | Minimap + modern MOBA combat feedback missing |

## 6. Procedural 3D (moba-asset-factory)

| Current | Gap |
|---------|-----|
| Primitives (box/cyl/sphere/cone/torus) composites | Primitive look; no bevel system, weighted normals, topology control |
| humanoid.py + architecture.py + mapgen.py | No layered cloth/armor/accessory composition, LOD builder, socket builder |
| Single map scene | No chunking |

## 7. Server gameplay rules

| Current | Gap |
|---------|-----|
| Movement/targeting/ability/cast/damage/minions/towers/economy implemented | No acceleration, structured targeting (cones/lines), tower protection struct, objective spawn system |

## Hard-coded values to data-drive
- `MatchSimulation.MapHalf = 28` → read from map DSL `mapSize`
- Camera `height=25 distance=12` → derive from map + configurable
- Hero spawn `(-24,-24)/(24,24)` fallback → already data-driven via `heroSpawnPoints`

## Priority recommendation
1. **DSL v2** (typed spatial/movement/combat contracts) — foundation for everything.
2. **Real map layout** (production scale, derived dims, bounds) — enables camera/movement.
3. **Map chunking** — scalable map generation/navigation.
4. **Camera + movement + navigation** — game feel.
5. **Procedural 3D upgrade + UI/UX + gameplay depth** — after foundations.

This is a large multi-phase effort. This pass focuses on foundations (DSL v2, map
scale/layout/bounds, camera clamping, map chunking) that are independently testable,
and documents the rest as explicit follow-on work.
