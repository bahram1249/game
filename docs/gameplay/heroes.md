# Heroes

Each hero has one basic attack and exactly Q/W/E/R. Hero content is data-driven.
See `content/schemas/hero.schema.json` and `content/examples/hero_*.json`.

## The 5 launch heroes

| id                    | role      | lane     | profile                                   |
| --------------------- | --------- | -------- | ----------------------------------------- |
| `hero_fire_mage`      | mage      | mid      | ranged magic burst, AoE nuke + burn       |
| `hero_iron_guardian`  | tank      | top      | high HP/armor, shield, stun, slow          |
| `hero_blade_dancer`   | fighter   | top      | cleave, whirlwind, charge, blade storm     |
| `hero_shadow_blade`   | assassin  | jungle   | dash, true-damage execute, poison, silence |
| `hero_arcane_archer`  | marksman  | bottom   | long range, root, piercing shot, barrage   |

Each hero exactly 4 abilities (Q/W/E/R) resolving to `content/examples/ability_*.json`.

## Hero fields

- `role`: tank/fighter/assassin/mage/marksman/support
- `lane`: top/mid/bottom/jungle/roam
- `stats`: health, mana, attack, armor, magicResist, moveSpeed, attackRange, attackInterval
- `abilities`: exactly 4 ability ids
- `assets`: model + icon refs (visual truth only)

## Multiplayer (Phase 5)

The server assigns heroes 5v5:
- max 5 players per team (`MatchSimulation.MaxPlayersPerTeam`)
- players are auto-assigned distinct heroes within their team (no duplicates)
- the `join` message may include an optional `heroId` request; invalid requests
  fall back to auto-assignment
- a full team rejects further joins with an `error`

Client: `--hero=<id>` picks a hero in offline mode; online mode sends the requested
hero id in `join`. Adding a 6th hero requires content only — no engine code.
