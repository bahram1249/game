# 5v5 Mobile MOBA — Unified Project Specification v1.0

## 1. Product
Build a stylized competitive 5v5 mobile MOBA:
- Android first; iOS-ready architecture
- 2 teams × 5 players
- 1 map
- top/mid/bottom lanes + jungle + river
- 5 initial heroes
- exactly 4 player abilities per hero: Q/W/E/R
- basic attacks
- melee/ranged/siege minions
- outer/inner/base towers
- team bases
- shop + basic items
- gold + XP
- death + respawn
- 10–15 minute target match

The engine must be reusable: adding Hero #50 must normally require content/data/assets, not a new engine subsystem.

## 2. Architecture
Final logical repositories:
moba-game-client/   -> Godot 4.x, GDScript, Android/iOS client
moba-game-server/   -> C#/.NET authoritative dedicated server
moba-content/       -> DSL, schemas, style, templates, assets, manifests
moba-tools/         -> validators, content CLI, Meshy integration
docs/               -> architecture/gameplay/art/networking/operations/AI
infra/              -> Docker Compose and deployment

Client responsibilities:
- input, camera, rendering, animation, VFX, audio, UI
- local presentation and carefully limited prediction/interpolation

Server responsibilities:
- authoritative simulation, validation, combat, movement authority,
  cooldowns, damage, gold, XP, death, respawn, minions, towers, victory

Infrastructure:
- PostgreSQL for persistence
- Redis for ephemeral coordination/state
- object storage/CDN for large assets

## 3. Source of truth
Three layers MUST remain separate.

A) Style truth:
STYLE_BIBLE_V1 + asset templates.
Defines visual language, proportions, materials, colors, budgets, scale and coordinates.

B) Game truth:
MOBA Game DSL.
Defines stats, abilities, effects, items, minions, towers, map gameplay metadata.
Server is authoritative.

C) Visual truth:
GLB, textures, animations, VFX, audio.
Visual assets MUST NOT contain gameplay truth.

## 4. DSL
Every content object is versioned:
- schemaVersion
- type
- id
- contentVersion

Core entities:
hero, ability, item, minion, tower, base, map, prop,
projectile, status_effect, buff, debuff, vfx, audio, animation,
objective, shop, spawn, wave.

Hero:
- role: tank/fighter/assassin/mage/marksman/support
- lane
- stats
- basic attack
- exactly Q/W/E/R
- styleRef
- visualTemplateRef
- model + icon references

Ability:
- slot
- targeting
- range/radius
- castTime
- cooldown
- resource cost
- effects
- scaling
- animation/VFX/SFX references

Item:
- category
- price/sell price
- stats
- passive/active
- build components
- icon/optional model

Minion:
- melee/ranged/siege
- stats
- movement/attack/targeting/reward data
- model

Tower:
- outer/inner/base
- health/armor/damage/range/attack interval
- target rules
- faction
- model

Map:
- dimensions
- spawn points
- lane paths
- tower sockets
- walkable/navigation regions
- jungle/river
- vision zones
- objectives
- bases
- shops
- visual modules

Gameplay metadata is NOT encoded by a mesh.

## 5. Style Bible — MOBA_FANTASY_V1
Style:
- stylized PBR
- medium realism
- bold, instantly readable silhouettes
- clean large forms
- medium-high readability from a top-down mobile camera
- controlled detail
- fantasy world
- no photorealism
- no random style drift
- no excessive micro-detail

Coordinate contract:
- 1 Godot unit = 1 meter
- Y is up
- forward = negative Z
- world-object origin = ground-contact center
- humanoid hero default pose = A-pose

Initial budgets:
Hero: target 25k / hard max 40k triangles; 1024 preferred / 2048 max
Minion: target 8k / hard max 14k; 1024
Tower: target 12k / hard max 22k; 1024
Item: target 3k / hard max 6k; 512–1024
Prop: target 3k / hard max 8k; 512–1024
Base: target 18k / hard max 30k; 1024–2048

Also control material count, draw calls, texture memory, overdraw, LOD and repeated-instance reuse.

## 6. Meshy pipeline
Never ask Meshy to invent the project style.

Pipeline:
Content spec -> Style Bible -> asset template -> visual spec ->
concept/reference -> Meshy -> GLB -> validation -> optional remesh/cleanup ->
rig/animation -> Godot import -> gameplay-camera test.

Heroes:
Prefer concept/reference image -> Image-to-3D or Multi-Image-to-3D -> GLB.
Concept should establish front/side/back, silhouette, costume, colors, weapon and proportions.

Items/simple props:
Text-to-3D or Image-to-3D may be used.

Maps:
DO NOT generate the entire map as one monolithic AI mesh.
Generate modular rocks, trees, bushes, walls, bridges, structures, tower modules,
base modules, lane/jungle decorations, then assemble gameplay map in Godot.

Meshy output is an asset source, not automatically production-ready.

## 7. Asset contract
Canonical runtime format: GLB.
Names: lowercase_snake_case.
No spaces, watermarks, logos or unintended text.
No unrelated background/floor/pedestal for isolated assets.
No accidental floating geometry.
No unavailable external texture links.
No secrets/API keys.
Asset metadata must contain:
assetId, assetType, styleRef, templateRef, version, source,
validationStatus, runtimePath, generation metadata.

Hero expected animations:
idle, walk, run, basic_attack, q, w, e, r, hit, death.
If Meshy rigging is inadequate, downstream rig/animation is mandatory before production.

## 8. Networking / anti-cheat
The client sends intent, never authoritative results.
Examples:
- cast_ability(abilityId, target/position)
- move(input)
- attack(target)
- buy_item(itemId)

Server validates ownership, state, cooldown, resource, range, target, timing,
then calculates damage/effects/gold/XP/death/victory.

Never trust client:
damage, gold, XP, cooldown completion, item ownership, kills, tower damage, victory.

Use server ticks, sequence numbers, snapshots/deltas, interpolation and reconciliation where justified.

## 9. Gameplay systems
Core systems:
- movement
- basic attacks
- abilities/effects
- health/resource
- cooldowns
- buffs/debuffs
- targeting
- projectiles
- collision
- minion waves
- lane navigation
- tower targeting
- shop/items
- gold/XP
- death/respawn
- match state
- victory

Minion wave data must be configurable:
spawn time, lane, composition, interval, scaling.

Map is modular visually but authoritative gameplay navigation remains explicit.

## 10. AI content factory
Logical roles:
1 Game Architect
2 Gameplay Designer
3 DSL/Schema Agent
4 Art Director
5 Meshy Prompt Agent
6 Asset Validator
7 Godot Engineer
8 Server Engineer
9 QA Agent
10 Documentation Agent

Flow:
request -> planner -> DSL -> visual spec -> Meshy prompt -> asset validation ->
client/server integration -> tests -> docs.

AI must read project docs before editing code.

## 11. Required documentation inside the project
docs/
- architecture/overview.md
- architecture/client.md
- architecture/server.md
- architecture/networking.md
- gameplay/rules.md
- gameplay/heroes.md
- gameplay/abilities.md
- gameplay/items.md
- gameplay/minions.md
- gameplay/towers.md
- gameplay/map.md
- content/dsl.md
- content/schemas.md
- content/versioning.md
- art/style-bible.md
- art/asset-contract.md
- art/meshy.md
- art/generation-workflow.md
- art/meshy-prompt-library.md
- networking/protocol.md
- networking/authoritative-model.md
- operations/local-development.md
- operations/deployment.md
- operations/monitoring.md
- ai/agents.md
- ai/prompts.md
- ai/rules.md

## 12. Development phases
Phase 0 Foundation:
repositories, docs, style, schemas, templates, validation, CI.

Phase 1 Offline vertical slice:
Godot map blockout, camera, one hero, movement, basic attack, dummy.

Phase 2 Combat:
4 abilities, resources, cooldowns, damage, death/respawn, UI.

Phase 3 MOBA:
minions, lanes, towers, base, gold, XP, shop, items.

Phase 4 Multiplayer:
dedicated server, room, authoritative simulation, snapshots, reconciliation.

Phase 5 5v5 vertical slice:
5 heroes, complete map, 5v5, items, minions, towers, base, victory.

Phase 6 Mobile:
LOD, texture/draw-call optimization, network optimization, device profiling.

Phase 7 Content factory:
AI agent, Meshy prompt generator, asset validator, content CLI, automated docs.

## 13. CI gates
Every change should validate:
- JSON schemas
- duplicate IDs
- references
- missing assets
- style/template references
- asset budgets
- client build
- server build
- unit/integration tests
- generated documentation consistency

## 14. MVP Definition of Done
A complete MVP has:
- two teams of five
- connected players
- movement/basic attacks
- four working abilities per hero
- minion waves/navigation
- towers
- shop/items
- gold/XP
- death/respawn
- base destruction
- server-authoritative victory
- ~10–15 minute match
- Android build
- validated content and assets
- passing CI
- complete documentation

## 15. Non-goals for MVP
Do not initially build ranked, clans, marketplace, skins economy,
spectator/replay, voice chat, multiple maps or hundreds of heroes.

## 16. Critical rule
Do not build everything in one giant change.
Freeze contracts first, build one vertical slice, validate it, then scale.
