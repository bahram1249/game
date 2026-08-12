# Protocol

Client sends **intent**; the server validates and broadcasts authoritative
**snapshots**. Transport is TCP with newline-delimited JSON (one message per line).
Sequence numbers on intents let the client reconcile ordering.

## Message envelope

Every message is a single line of JSON:

```json
{"type": "join", "name": "player1", "team": 0}
```

## Client → Server (intent only, never results)

| type    | fields | description |
|---------|--------|-------------|
| `join`  | `name` (string), `team` (0/1) | request to join a team; server assigns hero |
| `intent`| `seq` (int), `move`? {x,z}, `cast`? {slot, targetX, targetZ}, `attack`? {targetId}, `buy`? {itemId} | input intent for one tick |

Intent example:

```json
{"type":"intent","seq":42,"move":{"x":0.7,"z":-0.7},"cast":{"slot":"q","targetX":10,"targetZ":15}}
```

## Server → Client (authoritative)

| type      | fields | description |
|-----------|--------|-------------|
| `welcome` | `playerId`, `heroId`, `tickRate`, `team` | confirms join, tells client its hero |
| `snapshot`| `tick`, `entities[]`, `gold`, `xp`, `level`, `victory` | full authoritative world state |
| `error`   | `message` | invalid intent / join failure |

Snapshot entity shape:

```json
{"id":"h1","type":"hero","heroId":"hero_fire_mage","faction":"blue","team":0,"x":-22.0,"z":-22.0,"hp":550,"maxHp":550,"mana":350,"maxMana":350,"level":1}
```

Snapshot example:

```json
{"type":"snapshot","tick":123,"gold":180,"xp":55,"level":2,"victory":-1,"entities":[{...},{...}]}
```

`victory` is `-1` while playing, else the winning team (0 or 1).

## Rules

- `intent` is a request, not truth. Server ignores invalid intents (`error` is sent
  only for malformed JSON or unknown fields, not for legal-but-rejected intents).
- Damage, gold, XP, cooldowns, item ownership, kills, tower damage and victory are
  computed on the server. The client never sends them.
- See `authoritative-model.md`.
