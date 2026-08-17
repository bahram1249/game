"""Item and prop component builders.

Reusable item shapes: weapon-, armor-, magic-, movement-, utility-category items.
Kept deliberately low-poly (item budget target 3k tri).
"""

import bpy

import os
import sys
_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import primitives as prim
from scales import SCALE
from materials import factory as material_factory


def build_item(category="attack", faction="blue", color_override=None):
    """Build a single item as a root empty object."""
    root = bpy.data.objects.new(f"item_{category}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)
    mats = material_factory(faction)
    s = SCALE.item_scale

    if category == "attack":
        blade = prim.make_box("item_blade", size=(0.06 * s, 0.5 * s, 0.02 * s), y_offset=0.0)
        blade.parent = root
        blade.location = (0, 0, 0.28 * s)
        prim.apply_material(blade, mats["metal"])
        grip = prim.make_box("item_grip", size=(0.05 * s, 0.2 * s, 0.05 * s), y_offset=0.0)
        grip.parent = root
        grip.location = (0, 0, 0.08 * s)
        prim.apply_material(grip, mats["leather"])
        pommel = prim.make_sphere("item_pommel", radius=0.05 * s, segments=6, rings=4)
        pommel.parent = root
        pommel.location = (0, 0, 0.03 * s)
        prim.apply_material(pommel, mats["gold"])
    elif category == "defense":
        shield = prim.make_cylinder("item_shield", radius=0.3 * s, height=0.06 * s, segments=20)
        shield.parent = root
        shield.rotation_euler = (1.5708, 0, 0)
        shield.location = (0, 0, 0.25 * s)
        prim.apply_material(shield, mats["metal"])
        boss = prim.make_sphere("item_boss", radius=0.08 * s, segments=6, rings=4)
        boss.parent = root
        boss.location = (0, 0, 0.32 * s)
        prim.apply_material(boss, mats["gold"])
    elif category == "magic":
        orb = prim.make_sphere("item_orb", radius=0.2 * s, segments=14, rings=10)
        orb.parent = root
        orb.location = (0, 0, 0.22 * s)
        prim.apply_material(orb, mats["crystal"])
        base = prim.make_cone("item_orb_base", radius=0.14 * s, height=0.18 * s, segments=12)
        base.parent = root
        base.location = (0, 0, 0.07 * s)
        prim.apply_material(base, mats["gold"])
    elif category == "movement":
        boot_left = prim.make_box("item_boot_l", size=(0.14 * s, 0.22 * s, 0.22 * s), y_offset=0.0)
        boot_left.parent = root
        boot_left.location = (-0.09 * s, 0.02 * s, 0.11 * s)
        prim.apply_material(boot_left, mats["leather"])
        boot_right = prim.make_box("item_boot_r", size=(0.14 * s, 0.22 * s, 0.22 * s), y_offset=0.0)
        boot_right.parent = root
        boot_right.location = (0.09 * s, 0.02 * s, 0.11 * s)
        prim.apply_material(boot_right, mats["leather"])
    else:
        vial = prim.make_cylinder("item_vial", radius=0.12 * s, height=0.34 * s, segments=12)
        vial.parent = root
        vial.location = (0, 0, 0.22 * s)
        prim.apply_material(vial, mats["crystal"])
        cork = prim.make_box("item_cork", size=(0.1 * s, 0.06 * s, 0.1 * s), y_offset=0.0)
        cork.parent = root
        cork.location = (0, 0, 0.38 * s)
        prim.apply_material(cork, mats["wood"])
    return root


def build_monster(camp_type="wolves", faction="neutral"):
    """Neutral jungle monster. wolves = lean pack predator; gromp = bulky horned beast."""
    root = bpy.data.objects.new(f"monster_{camp_type}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)
    mats = material_factory("blue")

    if camp_type == "gromp":
        body = prim.make_sphere("gromp_body", radius=0.5, segments=10, rings=8)
        body.parent = root
        body.location = (0, 0, 0.55)
        body.scale = (1.3, 1.2, 1.0)
        prim.apply_material(body, mats["leather"])
        head = prim.make_sphere("gromp_head", radius=0.28, segments=8, rings=6)
        head.parent = root
        head.location = (0, 0, 0.85)
        prim.apply_material(head, mats["leather"])
        for i in range(2):
            horn = prim.make_cone(f"horn_{i}", radius=0.06, height=0.3, segments=8)
            horn.parent = root
            horn.location = (0.12 - i * 0.24, 0, 1.0)
            prim.apply_material(horn, mats["stone"])
        for i in range(4):
            leg = prim.make_cylinder(f"leg_{i}", radius=0.1, height=0.4, segments=8)
            leg.parent = root
            leg.location = (0.15 - (i % 2) * 0.3, 0.2 - (i // 2) * 0.4, 0.2)
            prim.apply_material(leg, mats["leather"])
    else:
        body = prim.make_box("wolf_body", size=(0.4, 0.5, 1.0), y_offset=0.0)
        body.parent = root
        body.location = (0, 0, 0.5)
        prim.apply_material(body, mats["leather"])
        head = prim.make_box("wolf_head", size=(0.3, 0.25, 0.45), y_offset=0.0)
        head.parent = root
        head.location = (0, 0, 0.85)
        prim.apply_material(head, mats["leather"])
        tail = prim.make_cone("wolf_tail", radius=0.05, height=0.4, segments=8)
        tail.parent = root
        tail.location = (0, 0, 0.45)
        tail.rotation_euler = (2.2, 0, 0)
        prim.apply_material(tail, mats["leather"])
        for i in range(4):
            leg = prim.make_cylinder(f"leg_{i}", radius=0.06, height=0.4, segments=8)
            leg.parent = root
            leg.location = (0.1 - (i % 2) * 0.2, 0.2 - (i // 2) * 0.4, 0.2)
            prim.apply_material(leg, mats["leather"])
    return root