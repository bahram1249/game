# Movement, Camera & Navigation

Data-driven contracts for game feel. Source of truth: `content/schemas/map.v2.schema.json`,
`content/examples/map_classic_3_lane_v2.json`, `moba-game-client/scripts/core/moba_camera.gd`,
`moba-game-client/scripts/core/chunk_loader.gd`.

## Coordinate contract
- 1 Godot unit = 1 meter, Y up, forward negative Z.
- World origin at map center. All bounds are in world meters.

## Map bounds (v2 DSL)
A map can define typed bounds in `bounds`:
```json
"bounds": {
  "world":     { "minX": -75, "maxX": 75, "minZ": -75, "maxZ": 75 },
  "playable":  { "minX": -70, "maxX": 70, "minZ": -70, "maxZ": 70 },
  "navigation":{ "minX": -70, "maxX": 70, "minZ": -70, "maxZ": 70 },
  "camera": {
    "hardBounds": { "minX": -75, "maxX": 75, "minZ": -75, "maxZ": 75 },
    "softBounds": { "minX": -68, "maxX": 68, "minZ": -68, "maxZ": 68 },
    "minZoom": 0.6, "maxZoom": 2.0, "followHeight": 40.0
  }
}
```

## Camera
`moba_camera.gd` (Camera3D):
- **Hard rule**: the camera can never expose outside the map. `_clamp_to_map()`
  clamps the camera origin so the viewport edge never leaves `hardBounds`,
  accounting for zoom.
- Bounds + zoom min/max + follow height are driven from the map DSL (`configure`).
- `set_zoom` clamps to `[minZoom, maxZoom]` and scales height/distance.
- Follows the hero with damping; pan offset support.

Accepted by `camera_test.gd` (15 asserts): all four corners in/out at min/max zoom.

## Navigation & movement
- Server derives `MapHalf` from `mapSize` and clamps hero movement to it (data-driven,
  no hardcoded 28m).
- Movement is server-authoritative; client drives animation + facing, not position.
- Chunks tile at world origins and assemble navigation via `navigationPortals`
  (see `map-chunking.md`).

## Map chunking
A v2 map defines `chunks` (grid of tiles with world origins + regionType) and
`chunkAssets` (per-region GLB). `chunk_loader.gd` loads each chunk GLB at its
origin; adjacent chunks align on the 30m grid. Falls back to a monolithic
environment GLB when no chunks are defined. Accepted by `chunk_test.gd`.
