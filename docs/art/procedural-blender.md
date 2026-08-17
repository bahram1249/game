# Procedural Blender Generation

The asset factory turns DSL + Style Bible + templates into GLB via Blender headless.

## Quality pass (Phase 5)
`moba-asset-factory/engine/quality.py` applies a professional finish to every
assembled mesh before export:
- `shade_smooth` on all polygons
- `Weighted_Normal` modifier (FACE_AREA) for intentional stylized normals
- preserves triangle budgets (adds no topology)

Automatic on every artifact type via the `build()` wrapper.

## Reusable layers (`moba-asset-factory/engine/`)
- `primitives.py` — box/cylinder/capsule/cone/sphere/plane/torus
- `quality.py` — smoothing + weighted normals + shading
- `materials.py` — stylized PBR factory (faction colors, metal/leather/stone/…)
- `scales.py` — centralized physical scale system
- `humanoid.py` — modular humanoid (pelvis/torso/head/arms/legs/feet) + armature
  + semantic animation contract
- `architecture.py` — tower/base/prop components
- `items.py` — item + monster components
- `abilities.py` — ability projectile/area/shield visuals from the ability DSL
- `mapgen.py` — monolithic map + modular `build_map_chunk` (base/lane/jungle/river)
- `animation.py` — semantic animation contract (13 names)
- `render_export.py` — GLB export + preview render
- `validation.py` — budgets/origin/orientation/material checks
- `builder.py` — spec → scene dispatch (+ quality pass)

## Deterministic & reproducible
- Output is fully reproducible from DSL + spec + generator version.
- Seeded/deterministic geometry; no random drift.
- Validated before promotion (see `docs/art/asset-factory.md`).

## Map generation pipeline
1. Map gameplay DSL → chunks + bounds + regions.
2. `build_map` (monolithic fallback) OR per-region `build_map_chunk`.
3. Client `chunk_loader.gd` assembles chunks at world origins.
4. Camera clamps to `bounds.camera.hardBounds`.
See `docs/content/map-chunking.md`.
