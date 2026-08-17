"""Ability and projectile visual components.

Abilities are gameplay DSL objects; this generates only their visual binding:
a projectile/effect mesh + a VFX anchor. Consumes the existing ability definition
(no new gameplay logic, no hard-coded hero logic).
"""

import bpy

import os
import sys
_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import primitives as prim
from materials import factory as material_factory


def build_ability(ability):
    """Build a projectile/effect model for an ability definition.

    Shape is chosen from damage type / effect types. Returns root empty object.
    """
    root = bpy.data.objects.new(f"ability_{ability.get('id', 'ability')}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)
    mats = material_factory("blue")

    targeting = ability.get("targeting", "self")
    effects = ability.get("effects", [])
    damage_type = _first_damage_type(effects)
    has_shield = _has_effect(effects, "shield")
    has_slow = _has_effect(effects, "slow") or _has_effect(effects, "burn")
    radius = float(ability.get("radius", 0.0))

    if targeting == "projectile" or targeting == "line":
        _build_projectile(root, mats, damage_type, radius)
    elif has_shield:
        _build_shield_orb(root, mats, radius)
    elif has_slow:
        _build_aoe_ring(root, mats, radius)
    else:
        _build_burst(root, mats, radius)
    return root


def _first_damage_type(effects):
    for e in effects:
        if e.get("type") == "damage":
            return e.get("damageType", "magic")
    return "magic"


def _has_effect(effects, kind):
    return any(e.get("type") == kind for e in effects)


def _build_projectile(root, mats, damage_type, radius):
    size = max(radius, 0.35) if radius > 0 else 0.35
    if damage_type == "physical":
        tip = prim.make_cone("proj_tip", radius=size * 0.5, height=size * 1.6, segments=8)
        tip.parent = root
        tip.rotation_euler = (1.5708, 0, 0)
        tip.location = (0, 0, 0)
        prim.apply_material(tip, mats["metal"])
        shaft = prim.make_cylinder("proj_shaft", radius=size * 0.22, height=size * 1.2, segments=8)
        shaft.parent = root
        shaft.location = (0, 0, 0)
        prim.apply_material(shaft, mats["gold"])
    else:
        orb = prim.make_sphere("proj_orb", radius=size * 0.5, segments=10, rings=8)
        orb.parent = root
        orb.location = (0, 0, 0)
        prim.apply_material(orb, mats["crystal"])
        trail = prim.make_cone("proj_trail", radius=size * 0.3, height=size * 1.4, segments=8)
        trail.parent = root
        trail.rotation_euler = (3.14159, 0, 0)
        trail.location = (0, 0, -size * 0.7)
        prim.apply_material(trail, mats["crystal"])


def _build_shield_orb(root, mats, radius):
    r = max(radius, 0.5) if radius > 0 else 0.5
    orb = prim.make_sphere("shield_orb", radius=r, segments=12, rings=8)
    orb.parent = root
    orb.location = (0, 0, r)
    prim.apply_material(orb, mats["crystal"])
    ring = prim.make_torus("shield_ring", major_radius=r * 1.1, minor_radius=0.06, segments=16, rings=8)
    ring.parent = root
    ring.location = (0, 0, r)
    prim.apply_material(ring, mats["gold"])


def _build_aoe_ring(root, mats, radius):
    r = max(radius, 1.2) if radius > 0 else 1.2
    ring = prim.make_torus("aoe_ring", major_radius=r, minor_radius=0.08, segments=24, rings=8)
    ring.parent = root
    ring.location = (0, 0, 0.08)
    ring.rotation_euler = (0, 0, 0)
    prim.apply_material(ring, mats["crystal"])


def _build_burst(root, mats, radius):
    r = max(radius, 0.8) if radius > 0 else 0.8
    for i in range(5):
        ang = i * 2 * 3.14159 / 5
        spike = prim.make_cone(f"burst_{i}", radius=r * 0.18, height=r * 0.9, segments=6)
        spike.parent = root
        spike.rotation_euler = (0, 0, ang)
        spike.location = (0, 0, 0.0)
        spike.rotation_euler = (1.5708, 0, ang)
        prim.apply_material(spike, mats["crystal"])