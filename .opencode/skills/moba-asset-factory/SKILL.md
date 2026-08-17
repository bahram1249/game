---
name: moba-asset-factory
description: Use when creating, inspecting, editing, or regenerating 3D visual assets (heroes, towers, minions, items, monsters, props, bases) for this MOBA via procedural Blender generation. Triggers on words like "generate asset", "create hero", "regenerate", "replace placeholder model", "asset factory", "moba asset", or GLB/mesh/3D asset tasks. The existing MOBA DSL is the source of truth; never invent a parallel DSL.
---

# MOBA 3D Asset Factory

Procedural, Blender-headless 3D asset generation for this MOBA. The existing DSL
(`content/examples/*.json` + `content/schemas/*.schema.json` +
`content/templates/*.json` + `content/style/STYLE_BIBLE_V1.json`) is the source of
truth. GLB files are output artifacts — never gameplay truth, never an editable source.

## First: inspect before acting

- Read `docs/MASTER_PROJECT_SPEC.md`, `content/style/STYLE_BIBLE_V1.json`,
  `content/schemas/*.schema.json`, `docs/art/asset-contract.md`.
- Check whether the entity already exists in `content/examples/` (search by id).
- Check the generation registry: `moba asset list`.

## Architecture map

- `moba-asset-factory/config.json` — central config (Blender version/executable,
  unit scale, coordinates, budgets, validation rules, render settings).
- `moba-asset-factory/bootstrap/blender_bootstrap.py` — detect/install/pin Blender.
- `moba-asset-factory/engine/` — reusable Blender components (primitives,
  materials, humanoid, architecture, items, animation, validation, render_export,
  builder dispatch).
- `moba-asset-factory/specs/<type>/<id>.spec.json` — editable **visual generation
  spec** distilled from DSL + template + Style Bible. Bump its `contentVersion` to
  create a new generation.
- `moba-asset-factory/registry/manifest.json` — lifecycle metadata + generation history.
- `moba-asset-factory/output/<type>/<id>/` — generated `model.glb`, `report.json`;
  `output/preview/<id>/preview.png` — rendered preview.
- CLI lives in `moba-tools` (`dotnet run --project moba-tools/src/Moba.Tools -- asset ...`).

## Workflow: create or edit an asset

1. **DSL first.** Create/edit the entity in `content/examples/` using its existing
   schema + template. Run `moba-tools validate` and fix all issues.
2. **Resolve the spec** (writes it if missing, prints if `--print`):
   ```
   dotnet run --project moba-tools/src/Moba.Tools -- asset spec hero hero_fire_mage
   dotnet run --project moba-tools/src/Moba.Tools -- asset spec hero hero_fire_mage --print
   ```
3. **Generate** (runs Blender headless, exports GLB + preview + validation report,
   records registry metadata):
   ```
   dotnet run --project moba-tools/src/Moba.Tools -- asset generate hero hero_fire_mage
   ```
   Exit 0 = validation passed. Exit 1 = generation or validation failure.
4. **Validate** (print the saved report):
   ```
   dotnet run --project moba-tools/src/Moba.Tools -- asset validate hero hero_fire_mage
   ```
5. **Inspect history / list**:
   ```
   dotnet run --project moba-tools/src/Moba.Tools -- asset history hero hero_fire_mage
   dotnet run --project moba-tools/src/Moba.Tools -- asset list
   ```

## Editing / regeneration (self-correction)

- To change visuals, edit the **spec** (`moba-asset-factory/specs/...`) — e.g.
  `visual.weapon`, `visual.headwear`, `visual.tier`, `visual.category`, `scaleStep`.
  Then bump `contentVersion` in the spec and re-run `generate`. History is preserved;
  the old GLB is never overwritten before the new one validates.
- Do NOT modify gameplay DSL to fix visual problems, and do NOT edit
  `STYLE_BIBLE_V1.json` to make an asset pass validation.
- If validation fails, read `output/<type>/<id>/report.json`, fix the spec, regenerate.
  Iterate (max ~5). Triangle budgets: hero 25k/40k, minion 8k/14k, tower 12k/22k,
  item 3k/6k, prop 3k/8k, base 18k/30k.

## Animation contract

Heroes/minions carry these semantic animations (baked as NLA actions into the GLB):
`idle, walk, run, move_backward, strafe_left, strafe_right, basic_attack, hit,
death, q, w, e, r`. The Godot runtime uses these names; never invent hero-specific
animation names in runtime code.

## Blender bootstrap

```
python3 moba-asset-factory/bootstrap/blender_bootstrap.py check
python3 moba-asset-factory/bootstrap/blender_bootstrap.py install
# CLI form:
dotnet run --project moba-tools/src/Moba.Tools -- asset blender check
dotnet run --project moba-tools/src/Moba.Tools -- asset blender install
```

## Placeholder migration (Phase 8)

- `moba asset list` reports placeholder runtime assets (12).
- To replace one: ensure the DSL entity exists, `asset generate`, verify
  `asset validate` passes, then copy the generated GLB over
  `content/assets/<type>/<id>/model.glb`, set `validationStatus: "approved"` in
  `content/assets/manifest.json`, and re-sync to the client (`moba-game-client/content/...`).
- Keep the placeholder until the replacement validates.

## Hard rules

- Never create a second DSL; never duplicate schemas/templates.
- Never put gameplay truth in GLB or Blender scenes.
- Never require manual Blender UI interaction.
- Never require Meshy for the procedural pipeline (Meshy prompts remain separate).
- Keep gameplay DSL independent from the Blender implementation.
- Respect Style Bible budgets and coordinates (1 unit = 1 m, Y up, forward -Z,
  origin at ground-contact center, A-pose for humanoids).
