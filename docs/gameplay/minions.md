# Minions

Melee/ranged/siege minions use wave configuration and lane navigation.
See `content/schemas/minion.schema.json` and `content/examples/minion_*.json`.

## Minion types

- `minion_melee_v1` — tanky-ish front line, short range (1.5 m)
- `minion_ranged_v1` — longer range (5 m), lower health
- `minion_siege_v1` — high health/armor, high range (7 m), bonus damage to structures

Stats: health, attack, armor, moveSpeed, attackRange, attackInterval, goldReward, xpReward.

## Waves

Waves are configured in `content/schemas/wave.schema.json` + `content/examples/wave_classic_v1.json`:
- `firstSpawnTime` and `interval` (seconds)
- per-lane `composition` (minion ids) and `scaling` (healthPerWave / attackPerWave)

The map DSL references the wave config via `gameplay.waveRefs`.

## Client handling (Phase 3)

`Minion` in the client loads stats from the DSL, spawns at the start of its lane path,
walks waypoint-to-waypoint, targets the nearest enemy when in range, and on death emits
`gold_reward`/`xp_reward` (credited to the match economy). `MinionSpawner` advances
waves and applies per-wave scaling. Adding a minion type = one content file.
