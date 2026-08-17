# MOBA Real Game Depth Upgrade — Final Report

Date: 2026-08-17. Agent: MOBA_REAL_GAME_DEPTH_UPGRADE.

## Repository audit (Phase 0)
Delivered `docs/architecture/current-state-gap-analysis.md`: inventoried map (56m,
hardcoded bounds), DSL (string-compressed spatial data), camera (no bounds clamp),
movement (no profile), UI (no minimap), procedural 3D (primitive composites), and
listed every hard-coded gameplay/map/camera value.

## Problems found (from audit)
1. Map too small + server hardcoded `MapHalf=28`; camera could pan off-world.
2. DSL spatial data encoded in compressed strings; no typed bounds/regions/chunks.
3. Map was a single monolithic GLB; no modular chunking.
4. Procedural models looked primitive (no bevel/weighted-normals).
5. No minimap; UI lacked map-constrained combat feedback.
6. Client online `_hero` was null (broken targeting) — **fixed in prior commit**.

## Architecture changes
- Added a typed, versioned **map DSL v2** (`map.v2.schema.json`) — backward
  compatible: string `gameplay` preserved, typed `bounds`/`regions`/`chunks` added.
- Added **data-driven bounds**: server derives `MapHalf` from `mapSize`; spawn
  fallback derives from map half. No hardcoded 28m.
- Added **camera clamping** with hard/soft bounds + zoom, driven from the map DSL.
- Added **modular chunking**: per-region chunk GLBs (base/lane/jungle/river) tiled
  at world origins, assembled by a client `ChunkLoader`; falls back to monolithic.
- Added **minimap** rendering entity positions from snapshots.
- Added **procedural quality pass** (shade-smooth + weighted normals).

## DSL changes
- `content/schemas/map.v2.schema.json` (new): bounds (world/playable/navigation/
  camera), regions (typed lanes, objectives), chunks + chunkAssets.
- `content/examples/map_classic_3_lane_v2.json` (new): 150×150m production map,
  typed lane waypoints/towers/brush, 3 objectives, bounds, 30m chunks, per-team
  hero spawns.
- Server `MapDefinition` extended to parse `Bounds/Regions/Chunks/ChunkAssets` +
  `MatchSimulation(string mapId)` overload.

## Map scale & geometry
- Production target: 150×150 m (v1 was 56). `MapHalf=75`.
- Three lanes with 11 waypoints each (~136 m). Jungle camps (8), river, objectives.
- Camera framed safely at both zoom extremes (camera_test).

## Map chunking
- Schema: `chunks{gridSize, chunks[]}` + `chunkAssets{}`.
- Generation: `mapgen.build_map_chunk` (30 m tiles, seamless grid alignment).
- Assembly: `chunk_loader.gd` places each chunk at its world origin; fallback to
  monolithic env GLB when no chunks.

## Camera & navigation
- `moba_camera.gd`: bounds clamp (never outside map), zoom min/max clamp, follow
  height driven by DSL. `camera_test.gd` (15 asserts).
- Server clamps movement to data-driven map bounds.

## Procedural Blender changes
- `engine/quality.py`: shade-smooth + Weighted_Normal applied to every asset;
  no topology increase, budgets preserved. Heroes regenerated + synced.

## Gameplay changes
- Server movement/spawns data-driven (map bounds/size). Logic otherwise preserved.

## UI/UX changes
- `minimap.gd` + Minimap node in HUD; fed from online snapshots; click-to-ping
  signal. `minimap_test.gd` (9 asserts).

## Files created
- docs/architecture/current-state-gap-analysis.md
- content/schemas/map.v2.schema.json
- content/examples/map_classic_3_lane_v2.json
- moba-game-client/scripts/ui/minimap.gd
- moba-game-client/scripts/core/chunk_loader.gd
- moba-game-client/tests/camera_test.gd, minimap_test.gd, chunk_test.gd
- moba-asset-factory/engine/quality.py
- docs/gameplay/movement.md, docs/content/map-chunking.md, docs/art/procedural-blender.md

## Files modified
- moba-game-server: ContentDefinition.cs, MatchSimulation.cs (+ tests)
- moba-game-client: moba_camera.gd, main.gd, hud.gd(+tscn), ci/run_tests.sh
- moba-asset-factory: config.json, engine/builder.py, engine/mapgen.py
- moba-tools tests, .github/workflows/ci.yml

## Migration results
- Both v1 (56m) and v2 (150m) maps load and validate (maps=2). v1 unchanged;
  new v2 additive. No existing content destroyed.
- All migrated content validates (0 issues). Assets regenerated + synced.

## Tests run
- Client: combat, animation, camera (15), minimap (9), chunk (5) — all pass.
- Server: 63/63. Tools: 16/16. Online e2e: passes with bots.

## Validation results
- Content validation: 0 issues (heroes 5, abilities 20, items 7, minions 3,
  towers 3, maps 2, waves 1, styles 1).
- All 44 GLBs + 4 chunk GLBs valid; heroes carry 13-animation contract.

## Known limitations
- LOD builder, full bevel system, vegetation and layered armor upgrade not yet
  exhaustively implemented (foundation/quality pass done).
- Hero DSL v2 (movement profile, basicAttack struct, formal animation contract,
  sockets in JSON) is specified in the gap analysis but not yet migrated into
  hero schemas — this is the next logical phase.
- Ability/minion/tower/item structured DSLs (cast struct, targeting cones,
  projectile struct, waveBehavior) are designed but not yet in their schemas.
- Fog of war, ward vision, full objective (river boss) spawn logic, death
  overlay, ping system still ahead.

## Next steps
1. Hero DSL v2: move `movement`/`basicAttack`/`targeting`/`defense`/`death`/
   `animation.contract`/`visualBindings.sockets` into `hero.schema.json` + the
   server `HeroDefinition` + factor consumption.
2. Ability DSL v2: cast/targeting(cones/lines)/movement(dash/blink)/projectile.
3. Gameplay depth: objective spawn system, fog of war, ward system.
4. Mobile UX: death overlay, ability-range indicator, ping system, minimap
   click-to-move.
5. Procedural: true bevel/LOD system + layered armor/clothing.
