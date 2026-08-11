# Local Development

The project is organized as logical repositories inside this workspace.

## Repositories

| Path                  | Stack            | Role                                        |
| --------------------- | ---------------- | ------------------------------------------- |
| `moba-game-client/`   | Godot 4.x/GDScript| input, camera, rendering, VFX, audio, UI    |
| `moba-game-server/`   | C#/.NET 10       | authoritative simulation, validation, economy|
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
dotnet run --project src/Moba.Server
```

The server exits non-zero if content validation fails. Run a Docker build from the
repo root: `docker build -f moba-game-server/Dockerfile -t moba-server .`

## Client

Open `moba-game-client/project.godot` in Godot 4.7+ and press Play.

Controls: WASD to move, left-click a unit to basic-attack, left-click ground to move,
Q/W/E/R to cast abilities. Headless combat test:

```
cd moba-game-client
godot --headless --path . --script res://tests/combat_smoke_test.gd
```

The client keeps a copy of the shared DSL under `moba-game-client/content/` (Godot's
`res://` does not traverse symlinks outside the project). Re-sync after DSL edits:

```
rsync -a --delete content/examples/ moba-game-client/content/examples/
rsync -a --delete content/style/ moba-game-client/content/style/
```

No server is required for the Phase 1→2 offline slice.

## Database / cache

Docker Compose for PostgreSQL and Redis is planned under `infra/`. Early phases run
client/server independently without persistence. See `docs/operations/deployment.md`.
