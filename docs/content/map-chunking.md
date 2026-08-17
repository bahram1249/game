# Map Chunking

Large MOBA maps are generated and maintained as modular chunks rather than a
single monolithic Blender scene or GLB.

## Schema
`content/schemas/map.v2.schema.json` → `chunks` + `chunkAssets`:
```json
"chunks": {
  "gridSize": 30.0,
  "chunks": [
    { "id": "c_0_0", "gridX": 0, "gridZ": 0,
      "origin": { "x": -60, "z": -60 }, "size": 30,
      "regionType": "base_chunk",
      "neighbors": ["e","s"],
      "navigationPortals": [{ "x": -45, "z": -45 }],
      "visualModule": "base" }
  ]
},
"chunkAssets": {
  "base_chunk": "assets/maps/classic_3_lane_v2/chunks/base.glb",
  "lane_chunk": "assets/maps/classic_3_lane_v2/chunks/lane.glb",
  "jungle_chunk": "assets/maps/classic_3_lane_v2/chunks/jungle.glb",
  "river_chunk": "assets/maps/classic_3_lane_v2/chunks/river.glb"
}
```

## Chunk generation (Blender)
`moba-asset-factory/engine/mapgen.build_map_chunk(visual, chunk)` builds a
self-contained ground plate + region-appropriate details for base/lane/jungle/
river tiles. Each chunk is authored in its local `0..size` grid and placed at its
world origin, so adjacent tiles align seamlessly on the `gridSize` grid.

Generate: run Blender build with `assetType: "map_chunk"` and the chunk in
`visual.chunk`.

## Client assembly
`moba-game-client/scripts/core/chunk_loader.gd` reads the map DSL and instantiates
each chunk GLB at `origin`. When a map has no `chunks`, the client falls back to
the monolithic `assets.environment` GLB. Verified by `chunk_test.gd`.

## Portal / connectivity
- Chunk boundaries align on the grid → visual, collision, and lane paths continue
  seamlessly (paths are data-driven, not baked into the mesh).
- `navigationPortals` declare cross-chunk traversal points.

## Recommended chunk size
30 m for a 150 m map (5×5 grid). Choose per-map based on travel time and asset
density; not a fixed rule.
