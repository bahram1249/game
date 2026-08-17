# Procedural 3D Asset Factory

Repository-native, AI-agent-driven procedural 3D asset generation. Blender runs
headless as the generation engine; the existing MOBA DSL is the single source of
truth. This is NOT a parallel DSL — it reuses `content/examples`, schemas,
templates and `STYLE_BIBLE_V1.json`.

## Architecture

```
existing DSL ──> schema ──> template ──> STYLE_BIBLE_V1
      │
      ▼
visual generation spec  (moba-asset-factory/specs/<type>/<id>.spec.json)
      │
      ▼
Blender procedural engine (moba-asset-factory/engine/, reusable components)
      │
      ├── model.glb (moba-asset-factory/output/<type>/<id>/model.glb)
      ├── preview.png (moba-asset-factory/output/preview/<id>/preview.png)
      └── report.json (validation)
      │
      ▼
asset registry (moba-asset-factory/registry/manifest.json — identity/version/history)
      │
      ▼
runtime promotion (content/assets/... — only after validation passes)
```

## Central config

`moba-asset-factory/config.json` holds: Blender version + executable path,
unit scale (1 unit = 1 m), coordinate system (Y up, forward -Z), export format
(GLB), asset roots, render settings, validation rules (triangle budgets).

## Commands (via moba-tools)

| Command | Purpose |
|---------|---------|
| `moba asset blender check` | Blender health check (detect/verify) |
| `moba asset blender install` | Bootstrap Blender (manual download + pin) |
| `moba asset spec <type> <id>` | Ensure generation spec for a DSL entity |
| `moba asset spec <type> <id> --print` | Print resolved spec |
| `moba asset generate <type> <id>` | Run Blender headless: GLB + preview + report + registry |
| `moba asset generate <type> <id> --version N` | Force a new generation version |
| `moba asset validate <type> <id>` | Print validation report |
| `moba asset history <type> <id>` | Lifecycle history |
| `moba asset list` | Registered assets + placeholder runtime count |

Run from repo root: `dotnet run --project moba-tools/src/Moba.Tools -- asset <sub> ...`

## Visual generation spec

`moba-asset-factory/specs/<type>/<id>.spec.json` is the editable build plan:

```json
{
  "assetType": "hero",
  "assetId": "hero_fire_mage",
  "template": "HERO_TEMPLATE_V1",
  "styleRef": "MOBA_FANTASY_V1",
  "contentVersion": 1,
  "faction": "blue",
  "visual": { "weapon": "staff", "headwear": "hood", "role": "mage", ... }
}
```

Edit `visual.*` and bump `contentVersion` to create a new generation. The DSL is
never modified by generation.

## Scale system

`moba-asset-factory/engine/scales.py` centralizes physical sizes: hero 1.8 m,
minion ~1.4 m, tower tier heights/widths, item scale, prop scale, humanoid segment
heights. All builders consume these so proportions stay consistent.

## Animation contract

Humanoid assets export these semantic animations (baked as NLA actions into GLB):
`idle, walk, run, move_backward, strafe_left, strafe_right, basic_attack, hit,
death, q, w, e, r`. The Godot runtime uses the same names for every hero.

### Runtime playback

`moba-game-client/scripts/core/animation_controller.gd` drives the contract:
- finds the GLB's AnimationPlayer (semantic names),
- plays idle/walk/run from horizontal velocity,
- rotates the model toward movement or the attack target,
- exposes one-shot triggers: `play_basic_attack`, `play_hit`, `play_death`,
  `play_ability("q"|"w"|"e"|"r")`.
Hero and Minion call `update()` each physics frame; `AbilitySystem.cast()` triggers
the ability animation. Verified by `moba-game-client/tests/animation_test.gd`.

## Ability & map assets

- `engine/abilities.py` builds projectile/area/shield visuals from the existing
  ability DSL (targeting, radius, effects, damageType). Generate with
  `moba asset generate ability <id>` (all 20 abilities validated).
- Map props (rock/tree/bush/pillar) generate via `engine/architecture.py`. Maps are
  assembled from modular props in Godot — never one monolithic mesh.

## Reusable engine components

`moba-asset-factory/engine/`:
- `primitives.py` — box/cylinder/capsule/cone/sphere/plane/torus primitives
- `materials.py` — stylized PBR material factory (faction colors, metal, leather…)
- `scales.py` — scale system
- `humanoid.py` — modular humanoid (pelvis/torso/head/arms/legs/feet) + armature
- `architecture.py` — tower/base/prop components
- `items.py` — item + monster components
- `animation.py` — semantic animation contract
- `render_export.py` — GLB export + preview render
- `validation.py` — budgets/origin/orientation/material checks
- `builder.py` — spec → scene dispatch
- `build.py` — headless entry point

## Validation

`moba asset validate` checks: triangle budget (vs Style Bible), ground contact
(min Z ≈ 0), orientation (Y-up, forward -Z), materials present, no external
texture references. Triangle budgets: hero 25k/40k, minion 8k/14k, tower 12k/22k,
item 3k/6k, prop 3k/8k, base 18k/30k.

## Placeholder migration

- `moba asset list` reports placeholder runtime assets.
- `scripts/migrate_placeholder.sh <type> <id>` promotes a validated generated GLB
  into `content/assets/` at the DSL `assets.model` path.
- The placeholder is only replaced after the generated asset passes validation
  (script refuses otherwise).
- `registry/migration-report.md` tracks status.
