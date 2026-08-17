# Asset Generation Workflow

Two generation paths produce visual assets. Both start from the same DSL and obey
the Style Bible; the procedural path (below) is repository-native and runs fully
headless.

## Path A — Procedural (Blender, no external service)

```
existing DSL ─> schema ─> template ─> STYLE_BIBLE_V1
        │
        ▼
visual generation spec ─> Blender components ─> GLB ─> validation ─> Godot
```

Commands (repo root):
```
dotnet run --project moba-tools/src/Moba.Tools -- asset spec hero hero_fire_mage
dotnet run --project moba-tools/src/Moba.Tools -- asset generate hero hero_fire_mage
dotnet run --project moba-tools/src/Moba.Tools -- asset validate hero hero_fire_mage
```
See `docs/art/asset-factory.md` for the full reference.

## Path B — Meshy (external, still supported)

```
Content spec -> Style Bible -> asset template -> visual spec ->
concept/reference -> Meshy -> GLB -> validation -> optional remesh/cleanup ->
rig/animation -> Godot import -> gameplay-camera test.
```

- Heroes: prefer concept/reference image → Image-to-3D or Multi-Image-to-3D.
- Items/simple props: Text-to-3D or Image-to-3D.
- Maps: generate modular props, never one monolithic AI mesh.
- Meshy prompts come from `moba-tools prompts` (see `docs/art/meshy.md`).
- Never ask Meshy to invent project style; never ship Meshy output unvalidated.

## Common rules (both paths)

- GLB is the canonical runtime format; lowercase_snake_case names; no watermarks/
  text/pedestals/backgrounds; no floating geometry; no external texture links.
- Visual assets must NOT contain gameplay truth.
- Any generated asset stays a placeholder until validation passes.
- Triangle budgets: hero 25k/40k, minion 8k/14k, tower 12k/22k, item 3k/6k,
  prop 3k/8k, base 18k/30k.
- Coordinates: 1 unit = 1 m, Y up, forward -Z, origin at ground-contact center,
  humanoids in A-pose.
