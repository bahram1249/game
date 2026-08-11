# Abilities

Abilities are pure data. Each hero references exactly 4 ability ids (Q/W/E/R) that
resolve to `content/examples/ability_*.json`. See `content/schemas/ability.schema.json`.

## Fields

- `abilitySlot`: q/w/e/r
- `targeting`: self, unit, ground, line, projectile
- `range` / `radius`: meters (1 Godot unit = 1 m)
- `castTime`, `cooldown`: seconds
- `cost`: { resource: mana/energy/health/none, amount }
- `effects[]`: type (damage/heal/slow/stun/silence/root/dash/knockback/shield/burn/mark/dispel),
  damageType (physical/magic/true), base, scaling, duration

## Client handling (Phase 2 scaffold)

`AbilitySystem` in the client enforces cooldown + resource, then applies effects:
- ground/self: affects all units in `radius`
- line/projectile: spawns a projectile that applies effects on impact/expiry
- damage: `base + scaling * caster.attack`, mitigated by target armor/magic resist
- slow/root/stun/burn: applied as timed status effects

Example: `ability_flame_burst` (Q) — ground AoE, magic damage 70 + 0.6×attack, 6s cooldown, 45 mana.
