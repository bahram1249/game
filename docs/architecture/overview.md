# Architecture Overview

The client, authoritative server, shared content (DSL) and tools are separate and
communicate over a defined protocol. See MASTER_PROJECT_SPEC.md for the full contract.

## Logical repositories

```
moba-game-client/   Godot 4.x, GDScript — Android/iOS client
moba-game-server/   C#/.NET — authoritative dedicated server
moba-content/       DSL, schemas, style, templates, assets, manifests (this workspace's content/)
moba-tools/         validators, content CLI, Meshy integration (planned)
docs/               architecture/gameplay/art/networking/operations/AI
infra/              Docker Compose and deployment (planned)
```

## Source-of-truth layering (must stay separate)

1. Style truth — `content/style/STYLE_BIBLE_V1.json` + asset templates.
2. Game truth — the JSON DSL under `content/`; the server is authoritative over it.
3. Visual truth — GLB/textures/animations/VFX/audio. Assets must NOT encode gameplay.

## Data flow

- Client sends intent (`move`, `cast_ability`, `attack`, `buy_item`) — never results.
- Server validates and simulates authoritatively; broadcasts snapshots/deltas.
- Both sides load the identical DSL JSON from `content/`.

See `client.md`, `server.md`, `networking/*`, and `operations/local-development.md`.
