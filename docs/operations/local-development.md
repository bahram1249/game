# Local Development

The project is organized as logical repositories inside this workspace.

## Repositories

| Path                  | Stack            | Role                                        |
| --------------------- | ---------------- | ------------------------------------------- |
| `moba-game-client/`   | Godot 4.x/GDScript| input, camera, rendering, VFX, audio, UI    |
| `moba-game-server/`   | C#/.NET 10       | authoritative simulation, validation, economy|
| `moba-tools/`         | C#/.NET 10       | content CLI: validate, prompts, assets, docs|
| `content/`            | JSON DSL         | shared gameplay truth (moba-content)        |
| `docs/`               | Markdown         | all project documentation                   |
| `ai/`                 | JSON/Markdown    | AI content-factory agents and prompts       |

## Content sharing

The shared `content/` directory is the single source of gameplay truth. Both sides
consume it:

- Server: `ContentLoader` anchors on `content/style/STYLE_BIBLE_V1.json` and loads
  every JSON by its `type` field, then runs `ContentValidator`.
- Client: copies the DSL into `moba-game-client/content/` (res:// cannot follow the
  symlink outside the project); the `Content` autoload ingests the same JSON. Edit
  the DSL in `content/` only, then re-sync the client copy.

## Server

```
cd moba-game-server
dotnet build Moba.slnx
dotnet test Moba.slnx
dotnet run --project src/Moba.Server --port 7777
```

The server exits non-zero if content validation fails, then listens on `0.0.0.0:7777`.
Run a Docker build from the repo root: `docker build -f moba-game-server/Dockerfile -t moba-server .`

## Client

Open `moba-game-client/project.godot` in Godot 4.7+ and press Play for the offline slice.

Controls (offline): WASD move, left-click unit to attack / ground to move, Q/W/E/R cast,
B shop.

### Multiplayer

Start the server, then:

```
godot --path moba-game-client -- --online --host=127.0.0.1 --port=7777
```

Run multiple clients to see shared authoritative state. Headless end-to-end check
(server must be running):

```
godot --headless --path moba-game-client --script res://tests/online_client_test.gd -- --host=127.0.0.1 --port=7777
```

Add `--profile` to any client run to overlay FPS/draw calls/memory/network bytes
(`moba-game-client/scripts/ui/profiler_overlay.gd`). Android export preset is at
`moba-game-client/export_presets.cfg`.

The client keeps a copy of the shared DSL under `moba-game-client/content/` (Godot's
`res://` does not traverse symlinks outside the project). Re-sync after DSL edits:

```
rsync -a --delete content/examples/ moba-game-client/content/examples/
rsync -a --delete content/style/ moba-game-client/content/style/
rsync -a --delete content/assets/ moba-game-client/content/assets/
```

Placeholder GLB assets (CC0, Khronos glTF-Sample-Assets) live under `content/assets/`
and are referenced by the DSL; see `docs/art/asset-contract.md`. Replace them with
Meshy GLBs by overwriting the same paths, then re-sync.

## Tools

```
cd moba-tools
dotnet test MobaTools.slnx
dotnet run --project src/Moba.Tools -- validate
dotnet run --project src/Moba.Tools -- prompts
dotnet run --project src/Moba.Tools -- assets
dotnet run --project src/Moba.Tools -- docs
```

`docs` regenerates `docs/gameplay/{heroes,abilities,items}.md` from content; run it
after any DSL change so CI's docs-consistency gate stays green.

## Database / cache

Docker Compose for PostgreSQL and Redis is planned under `infra/`. Early phases run
client/server independently without persistence. See `docs/operations/deployment.md`.
