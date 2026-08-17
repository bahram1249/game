"""Reusable architectural components for towers, bases, and map props."""

import bpy
from mathutils import Euler

import os
import sys
_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import primitives as prim
from scales import SCALE


def build_tower(tier="outer", faction="blue"):
    """Build a defensive tower. Returns root empty object.

    tiers: outer (low watchtower), inner (tall keep), base (fortress citadel).
    """
    spec = SCALE.tier(tier)
    height = spec["height"]
    width = spec["width"]
    root = bpy.data.objects.new(f"tower_{tier}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)

    from materials import factory
    mats = factory(faction)

    # base plinth
    plinth = prim.make_cylinder("plinth", radius=width, height=0.4, segments=24)
    plinth.parent = root
    plinth.location = (0, 0, 0.2)
    prim.apply_material(plinth, mats["stone"])

    # main shaft (tapered look via two stacked cylinders)
    shaft = prim.make_cylinder("shaft", radius=width * 0.55, height=height, segments=24)
    shaft.parent = root
    shaft.location = (0, 0, 0.4 + height / 2)
    prim.apply_material(shaft, mats["stone"])

    upper = prim.make_cylinder("upper", radius=width * 0.42, height=height * 0.4, segments=24)
    upper.parent = root
    upper.location = (0, 0, 0.4 + height + height * 0.2)
    prim.apply_material(upper, mats["stone"])

    # crenellation ring
    crown = prim.make_cylinder("crown", radius=width * 0.45, height=0.2, segments=24)
    crown.parent = root
    crown.location = (0, 0, 0.4 + height + 0.6)
    prim.apply_material(crown, mats["stone"])

    # crystal core gem
    gem = prim.make_sphere("core_gem", radius=0.18, segments=8, rings=6)
    gem.parent = root
    gem.location = (0, 0, 0.4 + height + 0.8)
    prim.apply_material(gem, mats["crystal"])

    # merlon ring around the crown
    ring_radius = width * 0.5
    merlon_height = 0.45
    ring_y = 0.4 + height + 0.6 + merlon_height / 2
    for i in range(8):
        import math
        ang = i * 2 * math.pi / 8
        merlon = prim.make_box(f"battlement_{i}", size=(0.22, merlon_height, 0.22), y_offset=0.0)
        merlon.parent = root
        merlon.location = (
            ring_radius * math.cos(ang),
            ring_radius * math.sin(ang),
            ring_y,
        )
        prim.apply_material(merlon, mats["stone"])
    return root


def build_base(faction="blue"):
    """Team base/nexus monument."""
    root = bpy.data.objects.new(f"base_{faction}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)
    from materials import factory
    mats = factory(faction)

    platform = prim.make_box("platform", size=(SCALE.base_width, 1.2, SCALE.base_depth), y_offset=0.0)
    platform.parent = root
    platform.location = (0, 0, 0.6)
    prim.apply_material(platform, mats["stone"])

    obelisk = prim.make_cone("obelisk", radius=1.4, height=4.5, segments=20)
    obelisk.parent = root
    obelisk.location = (0, 0, 1.2 + 2.25)
    prim.apply_material(obelisk, mats["crystal"])

    ring = prim.make_torus("shield_ring", major_radius=2.2, minor_radius=0.15, segments=24, rings=8)
    ring.parent = root
    ring.location = (0, 0, 3.2)
    ring.rotation_euler = Euler((1.5708, 0, 0))
    prim.apply_material(ring, mats["gold"])
    return root


def build_prop(prop_type="rock", faction="blue", scale_step=1.0):
    """Map prop: rock, tree, bush, wall, bridge pillar."""
    root = bpy.data.objects.new(f"prop_{prop_type}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)
    from materials import factory
    mats = factory(faction)

    if prop_type == "rock":
        rock = prim.make_sphere("rock", radius=0.6 * scale_step, segments=6, rings=4)
        rock.parent = root
        rock.location = (0, 0, 0.84 * scale_step)
        rock.scale = (1.2, 0.9, 1.4)
        prim.apply_material(rock, mats["stone"])
    elif prop_type == "tree":
        trunk = prim.make_cylinder("trunk", radius=0.18 * scale_step, height=1.6 * scale_step, segments=10)
        trunk.parent = root
        trunk.location = (0, 0, 0.8 * scale_step)
        prim.apply_material(trunk, mats["wood"])
        for i in range(4):
            ball = prim.make_sphere(f"canopy_{i}", radius=0.5 * scale_step, segments=6, rings=4)
            ball.parent = root
            ball.location = ((i % 2) * 0.5 - 0.25) * scale_step, ((i // 2) * 0.5 - 0.25) * scale_step, (1.8 + (i % 3) * 0.3) * scale_step
            prim.apply_material(ball, mats["cloth"])
    elif prop_type == "bush":
        for i in range(3):
            clump = prim.make_sphere(f"clump_{i}", radius=0.4 * scale_step, segments=6, rings=4)
            clump.parent = root
            clump.location = ((i % 3) - 1) * 0.3 * scale_step, 0, 0.4 * scale_step
            prim.apply_material(clump, mats["cloth"])
    else:
        pillar = prim.make_cylinder("pillar", radius=0.35 * scale_step, height=2.4 * scale_step, segments=14)
        pillar.parent = root
        pillar.location = (0, 0, 1.2 * scale_step)
        prim.apply_material(pillar, mats["stone"])
    return root