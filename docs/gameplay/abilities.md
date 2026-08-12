# Abilities

Abilities are pure data. Each hero references exactly 4 ability ids (Q/W/E/R) that
resolve to `content/examples/ability_*.json`. See `content/schemas/ability.schema.json`.

## Fields

- `abilitySlot`: q/w/e/r
- `targeting`: self, unit, ground, line, projectile, cone, direction
- `range` / `radius`: meters (1 Godot unit = 1 m)
- `castTime`, `cooldown`: seconds
- `cost`: { resource: mana/energy/health/none, amount }
- `effects[]`: type (damage/heal/slow/stun/silence/root/dash/knockback/shield/burn/mark/dispel),
  damageType (physical/magic/true), base, scaling, duration

## Server handling (Phase 5)

`MatchSimulation.CastAbility` applies every effect from the DSL:
- damage: `base + scaling × caster.attack`, mitigated by target armor/magic resist
- status effects (slow/stun/root/silence/burn/mark/knockback/shield) are applied as
  timed statuses on the target entity and decay each tick
- stunned/silenced heroes cannot move or act (`UpdatePlayers` checks statuses)
- own-team targets are never affected; radius is `radius` around the cast target

Example: `ability_pulverize` (tank E) — ground AoE, physical 90 + 0.7×attack, 1s stun.
