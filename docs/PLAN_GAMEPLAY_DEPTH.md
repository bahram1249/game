# Gameplay Depth Work Plan

Goal: turn the match into the core MOBA loop — jungle camps with neutral monsters,
meaningful level-up (stat scaling + ability rank), a real item shop economy
(recipes/build-from + priced progression), passive gold/XP income, shared XP
(assist/area), and bots that use gold/items/levels.

## Status (all steps DONE)

| # | Item | Verification |
|---|------|--------------|
| 1 | Level-up depth: stat scaling per level, mana regen, ability ranks (Q/W/E/R) | 5 server tests — level up scales attack/hp/mana + grants ability point; rank spend/Q cap; mana regen; ranked ability out-damages rank 1 |
| 2 | Economy: passive gold (2/s), shared XP/gold to nearby allies on hero kill, tower+base kill rewards | 3 server tests — passive gold accrues; nearby ally earns shared gold+xp; tower kill grants 150g |
| 3 | Item shop depth: components + recipes/buildsFrom with component cost discount, server-side sell/refund | 4 server tests — buy grants stats; recipe consumes components; recipe fails without components; sell refunds + removes stats |
| 4 | Jungle camps: neutral monster camps (wolves/gromp), spawn, aggro/leash, kill rewards, respawn timers, gromp buff | 5 server tests — camps spawn neutral monsters; monster kill grants gold/xp; camp respawns with new ids; leash reset on chase-out; spawn parsing across camp defs |
| 5 | Bots use economy: buy components+recipes, spend ability points | 3 server tests — bot buys item with gold; bot builds recipe from owned components; bot spends ability points on level-up |
| 6 | Client surfacing: HUD shows gold/xp/level/ability points+ranks, rank-up buttons, reward toasts; buy/sell/rank intents wired online; sell button server-authoritative | client parse OK, combat smoke (sell + victory) passes, online test — snapshot carries abilityRanks+abilityPoints, buy/rank round-trip |
| 7 | Docs + full suite + e2e | server 56, tools 12, client all pass, online e2e passes with bots |

## Deliverables
- Server: `PlayerState` (per-level stat scaling, ability points/ranks, mana regen,
  item mods preserved across level-ups), `MatchSimulation` (passive gold, shared
  kill rewards, structure rewards, item recipes + sell, jungle camps + monster
  AI + respawn, bot economy), `BotBrain` (economy + rank spending).
- Protocol: `rank` + `sell` intents; snapshot carries `abilityPoints`/`abilityRanks`.
- Content: 2 monsters + 2 camps + 3 item components; item recipes/buildsFrom;
  map `jungleSpawns`.
- Client: rank-up buttons + ability-points label + reward toasts; buy/sell/rank
  intents route to server online; sell is server-authoritative.
- Tools: monster prompts (20 total), content validate clean (7 items).

## Baseline note
- Server tests 35 -> 56 (21 new).
- Tools tests 11 -> 12.
- Content validate: heroes=5 abilities=20 items=7 minions=3 towers=3 maps=1 waves=1.
- Placeholders still 12 (CC0 GLBs) — real Meshy swap is separate.