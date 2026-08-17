"""Stylized PBR material factory for the MOBA asset factory.

Follows MOBA_FANTASY_V1: stylized PBR, medium realism, bold readable silhouettes,
controlled detail. Materials are named predictably and tuned once here.
"""

import bpy


def make_material(name, base_color=(0.6, 0.6, 0.6, 1.0), roughness=0.6, metallic=0.0):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
    if mat.use_nodes:
        # Principled BSDF default for EEVEE
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = base_color
            bsdf.inputs["Roughness"].default_value = roughness
            bsdf.inputs["Metallic"].default_value = metallic
    else:
        mat.diffuse_color = base_color
    return mat


def armor_material(faction="blue"):
    blue = (0.22, 0.36, 0.85, 1.0)
    red = (0.85, 0.22, 0.22, 1.0)
    return make_material(f"armor_{faction}", blue if faction == "blue" else red, 0.45, 0.15)


def cloth_material(color=(0.45, 0.28, 0.12, 1.0)):
    return make_material("cloth", color, 0.85, 0.0)


def metal_material(color=(0.55, 0.55, 0.58, 1.0)):
    return make_material("metal", color, 0.3, 0.75)


def leather_material(color=(0.3, 0.2, 0.12, 1.0)):
    return make_material("leather", color, 0.8, 0.0)


def stone_material(color=(0.45, 0.42, 0.38, 1.0)):
    return make_material("stone", color, 0.9, 0.0)


def crystal_material(color=(0.25, 0.6, 0.95, 1.0)):
    return make_material("crystal", color, 0.15, 0.1)


def wood_material(color=(0.4, 0.28, 0.15, 1.0)):
    return make_material("wood", color, 0.7, 0.0)


def gold_material(color=(0.9, 0.72, 0.2, 1.0)):
    return make_material("gold", color, 0.2, 1.0)


def factory(faction="blue"):
    """Bundle commonly used materials for one faction."""
    return {
        "armor": armor_material(faction),
        "primary": armor_material(faction),
        "secondary": gold_material(),
        "gold": gold_material(),
        "cloth": cloth_material(),
        "metal": metal_material(),
        "leather": leather_material(),
        "stone": stone_material(),
        "crystal": crystal_material(),
        "wood": wood_material(),
    }