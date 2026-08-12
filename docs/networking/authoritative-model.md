# Authoritative Model

The dedicated server owns all game truth. The client sends **intent only** — input,
not results. Never trust client-reported damage, gold, XP, cooldown completion, item
ownership, kills, tower damage or victory.

## What the client sends

- `move` — input vector (normalized)
- `cast` — ability slot + target position
- `attack` — target id
- `buy` — item id

## What the server computes

- position from move intents (speed-limited, clamped to map)
- damage, mitigation (armor/magic resist), kill credit
- gold/XP rewards and leveling
- cooldowns and resource costs
- item ownership (buy validates gold, applies stats)
- minion waves, tower targeting, base destruction
- victory

## Enforcement

`MatchSimulation.ApplyIntent` is the only entry point for client input:
- unknown/out-of-range seq is ignored (stale intent discard)
- buy rejects insufficient gold or full inventory
- casts only spend resources the player actually has

`MatchSimulation.Tick` advances the world deterministically and `TcpGameServer`
broadcasts full authoritative snapshots. The client renders snapshots and
interpolates; it never affects simulation results.

## Reconciliation

Intents carry monotonically increasing `seq`. The server ignores any intent with
`seq` lower than the last accepted for that player, so out-of-order delivery cannot
rewind state. See `protocol.md`.
