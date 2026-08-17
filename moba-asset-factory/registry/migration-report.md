# Asset Migration Report — placeholder → procedural
Generated 2026-08-17 by the MOBA 3D Asset Factory.

## Status

**11 runtime assets migrated** (placeholder GLBs replaced with generated, validated
assets in `content/assets/` + synced to the client). 1 placeholder remains: the
map environment (kept CC0 — procedural map is a Phase 6 extension).

| Type | Id | Triangles | Validated | Runtime |
|------|----|-----------|-----------|---------|
| hero | hero_fire_mage | 644 | approved | migrated |
| hero | hero_shadow_blade | 604 | approved | migrated |
| hero | hero_iron_guardian | 644 | approved | migrated |
| hero | hero_blade_dancer | 604 | approved | migrated |
| hero | hero_arcane_archer | 836 | approved | migrated |
| tower | tower_outer_v1 | 544 | approved | migrated |
| tower | tower_inner_v1 | 544 | approved | migrated |
| tower | tower_base_v1 | 544 | approved | migrated |
| minion | minion_melee_v1 | 548 | approved | migrated |
| minion | minion_ranged_v1 | 780 | approved | migrated |
| minion | minion_siege_v1 | 588 | approved | migrated |
| item | item_warblade | 60 | approved | icon-only (no runtime model) |
| item | item_aegis | 112 | approved | icon-only |
| item | item_ember_staff | 274 | approved | icon-only |
| item | item_speed_boots | 24 | approved | icon-only |
| monster | monster_wolf_v1 | 150 | approved | new content (no placeholder) |
| monster | monster_gromp_v1 | 360 | approved | new content (no placeholder) |
| map | map_classic_3_lane | — | placeholder | environment GLB kept (CC0) |

## Remaining work
- Map environment: generate modular props (rocks/trees/bushes) and assemble in
  Godot — do NOT generate the whole map as one mesh.
- Item icons: procedural previews exist; icons (`.webp`) still to be derived.
- Expand humanoid component variety (cloaks, helmets, faces) for silhouette
  distinctiveness before adding more heroes.
