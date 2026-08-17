"""Reusable humanoid construction components.

Builds a hero/minion from modular pieces: pelvis, torso, shoulders, head, arms,
hands, legs, boots. All proportions come from Scale. Materials come from the
passed material bundle. The result is an empty root object with child meshes so
GLB export keeps one root node per asset.
"""

import bpy
from mathutils import Euler

import os
import sys
_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import primitives as prim
from scales import SCALE


def build_humanoid(scale_step, materials, pose="A", faction="blue"):
    """Build a full humanoid. Returns root empty object with child meshes + armature.

    scale_step: a float fraction used to scale the whole body (hero 1.0, minion ~0.78).
    """
    h = SCALE.hero_height * scale_step
    root = bpy.data.objects.new(f"humanoid_{pose}", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)

    def place(obj, x, y, z, s=None, rot=None):
        obj.parent = root
        obj.location = (x, z, y)
        if s:
            obj.scale = (s[0], s[2], s[1])
        if rot:
            obj.rotation_euler = Euler((rot[0], rot[1], rot[2]))

    # --- pelvis (box) ---
    pelvis = prim.make_box("pelvis", size=(0.42, 0.16, 0.26), y_offset=SCALE.hip * h)
    place(pelvis, 0, SCALE.hip * h - 0.16 * h / 2, 0)
    prim.apply_material(pelvis, materials["armor"])

    # --- torso (upper box, slightly tapered) ---
    torso = prim.make_box("torso", size=(0.5, 0.34, 0.32), y_offset=(SCALE.torso_center * h))
    place(torso, 0, SCALE.torso_center * h - 0.32 * h / 2, 0)
    prim.apply_material(torso, materials["armor"])

    # --- chest/armor plate ---
    chest = prim.make_box("chest_plate", size=(0.52, 0.22, 0.34), y_offset=(SCALE.shoulders * h - 0.22 * h / 2))
    place(chest, 0, SCALE.shoulders * h - 0.16 * h, 0)
    prim.apply_material(chest, materials["secondary"])

    # --- shoulders ---
    for side, sx in (("L", -1), ("R", 1)):
        pad = prim.make_sphere(f"shoulder_pad_{side}", radius=0.16 * h, segments=6, rings=4)
        place(pad, sx * 0.30 * h, SCALE.shoulders * h, 0)
        prim.apply_material(pad, materials["armor"])

    # --- head ---
    head = prim.make_sphere("head", radius=0.16 * h, segments=8, rings=6)
    place(head, 0, SCALE.shoulders * h + 0.22 * h, 0)
    prim.apply_material(head, materials["leather"])

    # --- neck ---
    neck = prim.make_cylinder("neck", radius=0.05 * h, height=0.12 * h, segments=8)
    place(neck, 0, SCALE.shoulders * h + 0.08 * h, 0)
    prim.apply_material(neck, materials["leather"])

    # --- arms ---
    for side, sx in (("L", -1), ("R", 1)):
        arm = prim.make_cylinder(f"upper_arm_{side}", radius=0.065 * h, height=0.38 * h, segments=8)
        place(arm, sx * 0.30 * h, SCALE.shoulders * h - 0.10 * h, 0)
        prim.apply_material(arm, materials["armor"])
        forearm = prim.make_cylinder(f"forearm_{side}", radius=0.055 * h, height=0.34 * h, segments=8)
        place(forearm, sx * (0.30 * h + 0.2 * h), (SCALE.shoulders - 0.38) * h, 0)
        prim.apply_material(forearm, materials["leather"])
        hand = prim.make_sphere(f"hand_{side}", radius=0.07 * h, segments=5, rings=4)
        place(hand, sx * 0.42 * h, (SCALE.shoulders - 0.62) * h, 0)
        prim.apply_material(hand, materials["leather"])

    # --- legs ---
    for side, sx in (("L", -1), ("R", 1)):
        thigh = prim.make_cylinder(f"thigh_{side}", radius=0.09 * h, height=0.42 * h, segments=8)
        place(thigh, sx * 0.13 * h, SCALE.hip * h - 0.21 * h, 0)
        prim.apply_material(thigh, materials["armor"])
        calf = prim.make_cylinder(f"calf_{side}", radius=0.07 * h, height=0.42 * h, segments=8)
        place(calf, sx * 0.13 * h, SCALE.knee * h, 0)
        prim.apply_material(calf, materials["leather"])
        foot = prim.make_box(f"foot_{side}", size=(0.14, 0.1, 0.3), y_offset=0.0)
        place(foot, sx * 0.13 * h, 0.05, 0.04 * h)
        prim.apply_material(foot, materials["leather"])

    # --- cast root children under root for export ---
    add_humanoid_armature(root, h)
    return root


def add_humanoid_armature(root, height):
    """Add a minimal animation armature with semantically named bones.

    Bones: Root, Spine, Chest, Head, Upper_Arm_L/R, Lower_Arm_L/R,
    Upper_Leg_L/R, Lower_Leg_L/R. Created as an Armature empty so the exported
    GLB carries a skeleton Godot can play actions on.
    """
    arm_data = bpy.data.armatures.new("humanoid_armature")
    arm_obj = bpy.data.objects.new("Armature", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    arm_obj.parent = root
    arm_obj.location = root.location
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    bones = {
        "Root": (0.0, 0.0, height * 0.10),
        "Spine": (0.0, 0.0, height * 0.50),
        "Chest": (0.0, 0.0, height * 0.82),
        "Neck": (0.0, 0.0, height * 1.00),
        "Head": (0.0, 0.0, height * 1.10),
        "Upper_Arm_L": (-height * 0.20, 0.0, height * 0.82),
        "Lower_Arm_L": (-height * 0.22, 0.0, height * 0.62),
        "Upper_Arm_R": (height * 0.20, 0.0, height * 0.82),
        "Lower_Arm_R": (height * 0.22, 0.0, height * 0.62),
        "Upper_Leg_L": (-height * 0.09, 0.0, height * 0.45),
        "Lower_Leg_L": (-height * 0.09, 0.0, height * 0.25),
        "Upper_Leg_R": (height * 0.09, 0.0, height * 0.45),
        "Lower_Leg_R": (height * 0.09, 0.0, height * 0.25),
    }
    for name, (x, y, z) in bones.items():
        bone = arm_data.edit_bones.new(name)
        # vertical bones point from head down toward tail (tail below head)
        bone.head = (x, y, z)
        bone.tail = (x, y, z - height * 0.06)
    # Actually wire parent chains by name suffix
    chain_defs = [
        ("Root", None), ("Spine", "Root"), ("Chest", "Spine"),
        ("Neck", "Chest"), ("Head", "Neck"),
        ("Upper_Arm_L", "Chest"), ("Lower_Arm_L", "Upper_Arm_L"),
        ("Upper_Arm_R", "Chest"), ("Lower_Arm_R", "Upper_Arm_R"),
        ("Upper_Leg_L", "Root"), ("Lower_Leg_L", "Upper_Leg_L"),
        ("Upper_Leg_R", "Root"), ("Lower_Leg_R", "Upper_Leg_R"),
    ]
    bone_map = {b.name: b for b in arm_data.edit_bones}
    for name, parent_name in chain_defs:
        b = bone_map[name]
        if parent_name and parent_name in bone_map:
            b.parent = bone_map[parent_name]

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj


def add_weapon(root, weapon_type="sword", faction="blue", scale_step=1.0):
    """Attach a weapon to the root. Returns the weapon object (parented)."""
    h = SCALE.hero_height * scale_step
    from materials import factory
    mats = factory(faction)
    if weapon_type == "sword":
        blade = prim.make_box("blade", size=(0.08 * h, 0.6 * h, 0.02), y_offset=(SCALE.shoulders * h))
        blade.parent = root
        blade.location = (0.42 * h, -0.02 * h, SCALE.shoulders * h - 0.24 * h)
        prim.apply_material(blade, mats["metal"])
        guard = prim.make_box("guard", size=(0.18 * h, 0.05 * h, 0.05), y_offset=(SCALE.shoulders * h))
        guard.parent = root
        guard.location = (0.42 * h, 0.01 * h, SCALE.shoulders * h - 0.18 * h)
        prim.apply_material(guard, mats["gold"])
        return blade
    if weapon_type == "staff":
        staff = prim.make_cylinder("staff", radius=0.04 * h, height=1.4 * h, segments=8)
        staff.parent = root
        staff.location = (0.35 * h, 0.0, SCALE.shoulders * h - 0.7 * h)
        prim.apply_material(staff, mats["wood"])
        orb = prim.make_sphere("orb", radius=0.1 * h, segments=6, rings=4)
        orb.parent = root
        orb.location = (0.35 * h, 0.0, SCALE.shoulders * h + 0.05 * h)
        prim.apply_material(orb, mats["crystal"])
        return staff
    if weapon_type == "bow":
        bow = prim.make_torus("bow", major_radius=0.34 * h, minor_radius=0.025 * h, segments=16, rings=8)
        bow.parent = root
        bow.rotation_euler = Euler((0.0, 0.0, 1.5708))
        bow.location = (0.4 * h, -0.05 * h, SCALE.shoulders * h - 0.3 * h)
        prim.apply_material(bow, mats["wood"])
        return bow
    if weapon_type == "mace":
        mace = prim.make_sphere("mace_head", radius=0.14 * h, segments=6, rings=4)
        mace.parent = root
        mace.location = (0.42 * h, -0.02 * h, SCALE.shoulders * h - 0.1 * h)
        prim.apply_material(mace, mats["metal"])
        handle = prim.make_cylinder("mace_handle", radius=0.05 * h, height=0.5 * h, segments=8)
        handle.parent = root
        handle.location = (0.42 * h, 0.0, (SCALE.shoulders - 0.6) * h)
        prim.apply_material(handle, mats["leather"])
        return mace
    return None


def add_helmet_or_hood(root, kind="hood", faction="blue"):
    """Headwear: 'helmet' (metal cap) or 'hood' (leather cap)."""
    h = SCALE.hero_height
    from materials import factory
    mats = factory(faction)
    if kind == "helmet":
        cap = prim.make_sphere("helmet_cap", radius=0.18 * h, segments=7, rings=5)
        cap.parent = root
        cap.location = (0.0, 0.0, SCALE.shoulders * h + 0.24 * h)
        cap.scale = (1.0, 1.2, 1.2)
        prim.apply_material(cap, mats["metal"])
        return cap
    cap = prim.make_sphere("hood", radius=0.18 * h, segments=7, rings=5)
    cap.parent = root
    cap.location = (0.0, 0.0, SCALE.shoulders * h + 0.22 * h)
    cap.scale = (1.0, 1.1, 1.25)
    prim.apply_material(cap, mats["leather"])
    return cap