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
