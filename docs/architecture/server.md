# Server Architecture

C#/.NET owns authoritative simulation, validation, combat, economy, minions, towers,
respawn and victory. It exposes a TCP/JSON game server.

## Components

- `Content/` — loads + validates the shared DSL (`ContentLoader`, `ContentValidator`).
- `Simulation/` — `MatchSimulation` is the single authoritative world: heroes
  (movement from intents, basic attacks), minion waves (lane paths, scaling),
  towers (deterministic targeting), bases (victory), economy (gold/XP, shop).
  Runs on `GameLoop` at 30hz.
- `Networking/` — `Protocol` (JSON line messages) + `TcpGameServer` (accept,
  dispatch intents, broadcast snapshots).
- `Program.cs` — load/validate content, start server, run the tick loop.

## Authoritative boundaries

All client input goes through `MatchSimulation.ApplyIntent`, which validates
sequence, gold, inventory, and resources. `Tick` advances the world deterministically;
snapshots are the only thing the client sees. See `networking/*`.
