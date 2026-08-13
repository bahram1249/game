# Gameplay Rules

5v5, 3 lanes, jungle/river, minions, towers, base destruction, gold/XP, shop,
death/respawn, 10–15 minute target.

## Match flow (server-authoritative)

1. Players join a team (max 5 each); distinct heroes are assigned.
2. Minion waves spawn per `wave_classic_v1` (first at 15s, then every 30s).
3. Kills grant rewards: minion = its `goldReward`/`xpReward`; hero kill = 250 gold /
   150 XP (credited to the killer).
4. A dead hero respawns after **8s** at its team's base with full health/mana.
5. **Victory** — whichever comes first:
   - an enemy base is destroyed (`victoryReason: base_destroyed`), or
   - the match timer (10 min = 600s, configurable) expires; the team with more
     surviving structure HP (towers + bases) wins (`victoryReason: time_expired`).
6. After victory the simulation stops ticking; snapshots keep the final `victory`
   value.

## Timer

`MatchSimulation` runs at 30hz. `matchTimeLeft` is broadcast in every snapshot;
the client HUD renders it as `M:SS` (top-right). Match duration defaults to 600s
and is injectable for testing.

## Economy

- gold: minion kills + hero kills; spent in the shop (max 6 items)
- XP → level; each level +40 max HP; XP thresholds scale per level
