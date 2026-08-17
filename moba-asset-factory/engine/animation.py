"""Common animation contract for humanoid assets.

Semantic animation names (from HERO_TEMPLATE_V1 + spec):
  idle, walk, run, move_backward, strafe_left, strafe_right,
  basic_attack, hit, death, q, w, e, r

Each hero maps these semantics to its own keyframes; the RUNTIME only sees the
semantic name (no hero-specific naming hacks). Animations are stored as Actions
on the armature. Where a rig is not present (towers/items) the contract is
metadata-only: names are recorded in the report, not baked into geometry.
"""

import bpy

ANIMATION_CONTRACT = [
    "idle", "walk", "run", "move_backward", "strafe_left", "strafe_right",
    "basic_attack", "hit", "death", "q", "w", "e", "r",
]


def has_rig(obj):
    return obj is not None and obj.type == "ARMATURE"


def create_semantic_animations(arm_obj):
    """Create minimal pose actions for each contract name.

    Deterministic, seeded rotation offsets per bone. This is a real, importable
    set of actions on the armature so Godot sees the semantic names.
    """
    if not has_rig(arm_obj):
        return []
    created = []
    # only author keyframes for these bones to keep action size small
    animated_bones = [
        name for name in ("Root", "Spine", "Chest", "Head",
                          "Upper_Arm_L", "Lower_Arm_L", "Upper_Arm_R", "Lower_Arm_R",
                          "Upper_Leg_L", "Lower_Leg_L", "Upper_Leg_R", "Lower_Leg_R")
        if name in arm_obj.data.bones
    ]
    if not animated_bones:
        return []

    import math
    arm_obj.animation_data_create()
    anim_data = arm_obj.animation_data
    for idx, name in enumerate(ANIMATION_CONTRACT):
        action = bpy.data.actions.new(name)
        anim_data.action = action
        for bone_name in animated_bones:
            bone = arm_obj.pose.bones[bone_name]
            seed = (idx + 1) * 12.0
            rot_x = 0.08 * math.sin(seed + hash(bone_name) % 7)
            rot_z = 0.05 * math.cos(seed * 0.5)
            anim_profile = animation_profile(name)
            bone.rotation_mode = "XYZ"
            bone.rotation_euler = (anim_profile[0] * rot_x, rot_x * 0.5, anim_profile[1] * rot_z)
            bone.keyframe_insert(data_path="rotation_euler", frame=0)
            end_frame = 12 if name != "death" else 24
            bone.rotation_euler = (anim_profile[2] * rot_x * 0.4, rot_x * 0.2, 0.0)
            bone.keyframe_insert(data_path="rotation_euler", frame=end_frame)

        # Push to an NLA track so the glTF exporter emits it as a named action.
        track = anim_data.nla_tracks.new()
        track.name = name
        track.strips.new(name, 0, action)
        anim_data.action = None
        created.append(name)
        # reset pose for next action
        for bone in arm_obj.pose.bones:
            bone.rotation_euler = (0.0, 0.0, 0.0)
    return created


def animation_profile(name):
    """Return (start_x, start_z, end_x) rotation amplitude profile per semantic."""
    if name in ("idle", "hit"):
        return (1.0, 1.0, 0.2)
    if name in ("walk", "run", "move_backward", "strafe_left", "strafe_right"):
        return (0.6, 0.6, 0.4)
    if name == "basic_attack":
        return (1.2, 0.8, -0.4)
    if name == "death":
        return (1.6, 1.0, 1.2)
    # q/w/e/r ability anims
    return (0.9, 0.9, 0.5)