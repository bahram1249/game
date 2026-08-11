# Heroes

Each hero has one basic attack and exactly Q/W/E/R. Hero content is data-driven.

See `content/schemas/hero.schema.json` and `content/examples/hero_fire_mage.json`.

## Hero fields

- `role`: tank/fighter/assassin/mage/marksman/support
- `lane`: top/mid/bottom/jungle/roam
- `stats`: health, mana, attack, armor, magicResist, moveSpeed, attackRange, attackInterval
- `abilities`: exactly 4 ability ids (Q/W/E/R)
- `assets`: model + icon refs (visual truth only, never gameplay)

## Example: hero_fire_mage

- role mage, lane mid
- 550 HP / 350 mana, 42 attack, 18 armor, 22 magic resist, 5 move speed
- Q flame_burst (AoE nuke), W fire_wall (line + slow), E burning_orbit (self AoE + burn),
  R meteor (big AoE + stun)

## Client handling (Phase 1→2 scaffold)

`Hero` in the client loads stats + ability ids from the DSL, moves with WASD/click,
basic-attacks a targeted unit when in range, and casts Q/W/E/R through the
`AbilitySystem`. Adding a 6th hero requires content/data only — no engine code.
