# MOBA Project — Compressed Working Context

## Repos (single git repo at repo root)
- moba-game-client/  Godot 4.7 GDScript, Mobile renderer
- moba-game-server/  C#/.NET 10 authoritative server
- moba-tools/        C#/.NET 10 content CLI
- content/           shared DSL + CC0 placeholder GLBs
- docs/ ai/          docs + agent prompts

## Completed phases (all committed, all tests green)
- P0-2 foundation/offline slice/combat
- P3 MOBA (minions/lanes/towers/base/economy/shop)
- P4 multiplayer (TCP/JSON-line protocol, delta snapshots, authoritative sim)
- P5 5v5 (5 heroes, per-hero abilities, server hero assignment)
- P6 mobile (delta snapshots 98% bw cut, profiler, culling, Android preset)
- P7 content factory (moba-tools validate/prompts/assets/docs)
- MVP flow (death/respawn 8s, 10min match timer, time-expiry victory)
- Android APK (debug, signed, at build/android/)

## Protocol (docs/networking/protocol.md)
- TCP + newline JSON. C->S: join {name,team,heroId?}, intent {seq, move{x,z}, cast{slot,targetX,targetZ}, attack{targetId}, buy{itemId}}. S->C: welcome, snapshot {tick, gold, xp, level, victory, victoryReason, matchTimeLeft, full, removed[], entities[]}, error.

## Server key facts
- MatchSimulation: 30hz, AddPlayer (5/team, distinct heroes, requested heroId), Tick, CastAbility (all DSL effects + statuses), kill gold/xp, respawn, CheckVictory (base_destroyed / time_expired), MatchTimeRemaining.
- TcpGameServer: BroadcastSnapshot with per-connection deltas (full every 30 + on join).
- Tests: 35 (ContentLoader, Networking incl TCP + simulation).

## Client key facts
- main.gd offline + --online mode (--host/--port/--hero/--profile). HUD (hp/mana/gold/xp/timer/inventory/shop). 
- snapshot_renderer.gd spawns/updates entities from snapshots; handles full+delta; hides dead.
- game_client.gd StreamPeerTCP line-buffered; bytes_sent/received counters.
- model_loader.gd: loads GLB from res://content/<assets path>, auto-scales to target height (1.8), grounds it, forces materials UNSHADED (fix for black-render bug).
- main.tscn: camera current=true; lighting = WorldEnvironment ambient 1.2 + sun 2.0; ground/lanes unshaded.
- Controls (offline/desktop): WASD move, LMB attack/move, QWER cast, B shop. NO touch controls yet.
- Tests: combat_smoke_test.gd (~29 assertions) + online_client_test.gd (3 e2e).

## Tools
- moba-tools commands: validate, prompts (15 resolved), assets, docs. Tests: 11.
- Docs auto-generated: docs/gameplay/{heroes,abilities,items}.md.

## Content
- 5 heroes (fire_mage mage, iron_guardian tank, blade_dancer fighter, shadow_blade assassin, arcane_archer marksman), 20 abilities, minion_melee/ranged/siege, towers outer/inner/base, 4 items, wave_classic_v1, map_classic_3_lane.
- 12 CC0 GLBs (Khronos glTF-Sample-Assets) in content/assets/ + manifest.json.

## Known quirks / environment
- macOS M3, Homebrew, Godot 4.7.1 headless + OpenGL/Metal.
- Movie-writer & get_root().get_texture() captures are UNRELIABLE for diagnosing 3D (top-down shaded surfaces render black in movie-writer). Trust: unshaded materials + real window user report.
- JDK 26 at /opt/homebrew/opt/openjdk/libexec/openjdk.jdk/Contents/Home; Android SDK at ~/Library/Android/sdk (platform-34, build-tools 34.0.0). Android export works.
- Client .gitignore: .godot/, export_presets.cfg, export/, build/.
- Named-args with `=` are rejected in this Godot's GDScript (use positional).
- `match` is a reserved word (avoid as var name in GDScript).

## Current plan
See docs/PLAN_POST_MVP.md. Steps: 1 Bots/AI, 2 Match UX, 3 Touch controls, 4 CI Android, 5 Infra/ops, 6 Meshy assets.
