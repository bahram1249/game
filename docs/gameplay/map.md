# Map

Visual assets are modular. Gameplay navigation, sockets, spawns and paths are
explicit data. See `content/schemas/map.schema.json` + `content/examples/map_classic_3_lane.json`.

## Gameplay data (strings in the DSL)

- `spawnPoints`: `name:x,z` — team bases
- `towerSockets`: `<lane>_<tier>_<faction>:x,z` — 12 sockets (2 per lane per side)
- `lanePaths`: `<lane>:x,z|x,z|...` — waypoint paths per lane
- `waveRefs`: wave config ids
- `walkableAreas`, `visionZones`: named regions

Coordinate convention: Y-up, 1 unit = 1 m, world origin at map center. Blue marches
top→bottom lanes from negative to positive; red uses the reversed path.

## Client handling (Phase 3)

`main.gd` parses the map DSL to build towers (blue/red by socket suffix), bases,
and passes lane paths to `MinionSpawner`. The environment stays a visual blockout;
gameplay truth is the JSON data.

## v2 production-scale map (map_classic_3_lane_v2)

`schemaVersion "2.0"` map adds typed spatial structures on top of the string
gameplay block (backward compatible):

- **mapSize**: 150×150 m (vs 56 for v1). Server derives `MapHalf=75`.
- **bounds**: world/playable/navigation/camera (hard+soft, zoom, followHeight).
  Camera clamps to these — never exposes outside the map (`moba_camera.gd`,
  `camera_test.gd`).
- **regions.lanes**: typed lane waypoints/width/towerPositions/brush/nav tags.
- **regions.objectives**: neutral objective + epic monster spawn/respawn/leash/reward.
- **chunks + chunkAssets**: modular 30 m tiles (base/lane/jungle/river) assembled
  by `chunk_loader.gd` (`chunk_test.gd`).
- **heroSpawnPoints**: per-team spawn overrides (team0 -64,-64).

Generation: `moba-tools asset generate map map_classic_3_lane_v2`.

See `docs/gameplay/movement.md`, `docs/content/map-chunking.md`.
