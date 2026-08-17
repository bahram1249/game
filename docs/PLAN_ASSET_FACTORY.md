# MOBA 3D Asset Factory — Implementation Plan

Adds a repository-native, AI-agent-driven procedural 3D asset generation and editing
system. Blender headless is the local generation engine. The existing MOBA DSL
(content/examples + schemas + templates + STYLE_BIBLE_V1) is the single source of
truth. No parallel DSL.

## Status: ALL PHASES COMPLETE + MIGRATED (2026-08-17)

- Blender 5.2.0 LTS installed and pinned at `/Applications/Blender/Blender.app`.
- 20/20 DSL entities generated + validated through Blender headless.
- Hero GLBs carry the full 13-animation semantic contract; Godot imports them.
- Full lifecycle (spec → generate → validate → history → regenerate v2 → rollback) demonstrated.
- OpenCode skill installed at `.opencode/skills/moba-asset-factory/`.
- **11 runtime assets migrated**: heroes/towers/minions placeholders replaced with
  generated GLBs in `content/assets/` and synced to `moba-game-client/content/assets/`;
  manifests marked approved; orphaned placeholder textures removed. 1 placeholder
  remains (map environment, kept CC0).
- Test totals: tools 16 (4 new), server 56, client all pass, online e2e passes.

## Phases (completed)

## Inventory (Phase 1 — DONE)

- Content DSL: 5 heroes, 20 abilities, 7 items, 3 minions, 3 towers, 2 monster
  defs, 2 jungle camps, 1 map, 1 wave — under `content/examples/*.json`.
- Schemas: `content/schemas/*.schema.json` (hero/ability/item/minion/tower/map/wave).
- Templates: `content/templates/*.json` (HERO/MINION/TOWER/ITEM/BASE/PROP/MAP).
- Style Bible: `content/style/STYLE_BIBLE_V1.json` (MOBA_FANTASY_V1, frozen) —
  budgets (hero 25k/40k, minion 8k/14k, tower 12k/22k, item 3k/6k), coords
  (1 unit = 1 m, Y up, forward -Z, origin = ground-contact center, A-pose).
- Placeholders: `content/assets/{heroes,towers,minions,items,maps}/*/model.glb`
  + `content/assets/manifest.json` (12 unapproved, validationStatus).
- Tools: `moba-tools` C# CLI (validate / prompts / assets / docs). Content model
  shared from `Moba.Server.Content` (ContentRegistry, ContentLoader).
- Meshy pipeline: `ai/prompts/*.md` templates + `PromptGenerator` (20 prompts).
- Godot: `ModelLoader` auto-normalizes GLBs (aim 1.8 m height, ground contact).
- OpenCode: repo-local auto-loaded skills via `.opencode/skills/<name>/SKILL.md`.
- Blender: NOT installed. Homebrew available; `blender` cask (5.2.0) installable
  headless. macOS arm64.

## Phases

| # | Phase | Deliverables |
|---|-------|--------------|
| 2 | Blender bootstrap | `moba-asset-factory/bootstrap/` detect/install/pin/health-check; `moba asset blender setup\|check`; central `config.json` (blenderVersion, executable, unit scale, coords, budgets, validationRules) |
| 3 | Generation foundation | `moba-asset-factory/engine/` reusable components (primitives, materials, humanoid, architecture, weapons, props, rig, animation, render, export, validate) + `build.py` orchestrator: spec -> scene -> GLB -> preview -> validation report |
| 4 | Asset lifecycle | spec files `moba-asset-factory/specs/<type>/<id>.spec.json` (generated+editable), registry `moba-asset-factory/registry/manifest.json` (identity, version, history, status), CLI `asset create/edit/generate/validate/preview/history` |
| 5 | Hero pipeline | humanoid components, full animation contract (idle/walk/run/strafe/basic_attack/hit/death + q/w/e/r), weapon/armor components, ability visual bindings, hero regeneration from DSL |
| 6 | Other assets | tower, minion, item, base, prop, monster generators |
| 7 | Agent integration | `.opencode/skills/moba-asset-factory/SKILL.md`, agent workflow, CLI commands |
| 8 | Placeholder migration | inventory -> DSL map -> generate -> validate -> safe promote (keep fake until validated) |
| 9 | E2E verification | create/edit/regenerate hero + tower + minion + item from text/DSL; validation; Godot import check; full suites green |

## Key contracts (no new DSL, no style drift)

- Source of truth remains `content/examples/*.json` + schemas + templates + style bible.
- Visual generation spec (`*.spec.json`) is the ONLY new, non-DSL artifact: it maps
  an existing DSL entity + template + style into concrete Blender build parameters.
- GLB remains output-only; never gameplay truth.
- New dir: `moba-asset-factory/` for bootstrap, engine, specs, registry, output.
- CLI extension lives in `moba-tools` (reuses Program.cs conventions + ContentLoader).