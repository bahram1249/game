# MOBA Post-MVP Work Plan

Scope: all suggested items, executed step by step with verification after each step.
Nothing is committed until verified green.

## Order (dependency-aware)

| # | Item | Why now | Verification |
|---|------|---------|--------------|
| 1 | Bots / AI (server) — DONE | Foundation: makes a 5v5 match testable solo, needed before Match UX polish | server tests (bot joins, moves, fights) — 38 pass; `--bots N` CLI fills teams |
| 2 | Match UX (client+server) — DONE | hero select, team assignment, end-of-match screen, scoreboard | server protocol tests + client headless test — scoreboard (kills/deaths) in snapshots, hero-select scene, victory scoreboard all verified |
| 3 | Touch controls (client) — DONE | virtual joystick + tap-to-cast for Android | client parse + offline/online + touch headless run — 0 errors; suites green |
| 4 | CI Android build — DONE | Android APK export-debug job added to CI | YAML valid (5 jobs), local --export-debug produces signed APK; job mirrors it |
| 5 | Infra / ops — DONE | Docker Compose (PostgreSQL + Redis), server container, monitoring doc | compose config validates; server image builds + runs (join→welcome verified); full stack blocked on local port 6379 conflict (env, not config) |
| 6 | Meshy assets — DONE (pipeline) | replace CC0 placeholders; prompts already generated | `moba-tools assets --placeholders` reports 12; manifest test added (12 pass); actual Meshy generation needs an API key (none in repo) |

Each step: implement -> run full test suites (server, tools, client, e2e) -> report -> next.

## Current baseline (from previous phases)
- Server: C#/.NET 10 authoritative sim, 30hz, delta snapshots, 5v5 hero assignment,
  death/respawn, match timer, victory. 35 tests.
- Client: Godot 4.7, offline slice + online mode, ModelLoader (auto-scale GLBs),
  profiler, Android export preset. 29+ smoke assertions.
- Tools: moba-tools CLI (validate/prompts/assets/docs). 11 tests.
- Content: 5 heroes, 20 abilities, 3 minions, 3 towers, 4 items, wave config, 12 CC0 GLBs.
- Docs: full spec + per-phase docs. CI: server/client/tools/e2e jobs.
