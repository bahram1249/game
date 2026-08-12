# Towers

Outer/inner/base towers are server-authoritative in the full design and use
deterministic target rules. See `content/schemas/tower.schema.json` and
`content/examples/tower_*.json`.

## Types

- `tower_outer_v1` — lane front, 2800 HP, 120 damage
- `tower_inner_v1` — 3200 HP, 140 damage
- `tower_base_v1` — 5000 HP, 180 damage

## Target rules (deterministic)

1. Enemies (minions first) within `range`
2. Among candidates, attack the nearest
3. Towers do not target other towers

## Client handling (Phase 3)

`Tower` in the client is spawned from the map DSL `towerSockets` (each socket names
`<lane>_<tier>_<faction>:x,y`). It auto-attacks on its interval, emits
`tower_damaged`/`tower_destroyed`, and marks itself destroyed at 0 HP.
