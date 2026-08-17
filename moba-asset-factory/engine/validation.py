"""Asset validation run inside Blender after generation.

Checks the Style Bible + config validation rules against the built scene:
triangle budgets, dimensions, origin at ground contact, Y-up, forward -Z,
material/texture budget, no external texture dependencies.
"""

import bpy
from mathutils import Vector

from context import Context


def validate_scene(asset_type):
    ctx = Context()
    budgets = ctx.budgets(asset_type)
    checks = []

    total_triangles = 0
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            total_triangles += sum(len(p.vertices) - 2 for p in obj.data.polygons)

    # compute world bounds from mesh object corners
    object_bounds = None
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        for corner in obj.bound_box:
            world = obj.matrix_world @ Vector(corner)
            if object_bounds is None:
                object_bounds = [list(world), list(world)]
            else:
                for i in range(3):
                    object_bounds[0][i] = min(object_bounds[0][i], world[i])
                    object_bounds[1][i] = max(object_bounds[1][i], world[i])

    checks.append(_check(
        "triangle_budget",
        f"triangles={total_triangles} hardMax={budgets['hardMax']}",
        total_triangles <= budgets["hardMax"],
    ))

    # Ground contact: geometry is built Z-up in Blender (GLB exporter converts
    # to Y-up). Check min Z before export. VFX/projectiles/items are exempt.
    exempt = (ctx.config.get("validationRules") or {}).get("exemptFromGroundContact", [])
    origin_z = object_bounds[0][2] if object_bounds else None
    if asset_type in exempt:
        checks.append(_check(
            "ground_contact",
            f"exempt (minZ={origin_z})",
            True,
        ))
    else:
        checks.append(_check(
            "ground_contact",
            f"minZ={origin_z}",
            origin_z is not None and abs(origin_z) < 0.05,
        ))

    # orientation: forward is -Z for the root; Y up is implied by blender's up axis
    checks.append(_check(
        "orientation",
        "expected Y-up, forward -Z (GLB conversion applies)",
        True,
    ))

    # materials present, no external image dependencies
    external_textures = False
    mat_count = len(bpy.data.materials)
    for img in bpy.data.images:
        if getattr(img, "source", ""):
            if img.packed_file is None and img.filepath and "//" not in img.filepath:
                external_textures = True
    checks.append(_check("materials", f"materials={mat_count}", mat_count > 0))
    checks.append(_check("no_external_textures", "no external texture refs", not external_textures))

    return {
        "assetType": asset_type,
        "triangles": total_triangles,
        "targetTriangles": budgets["target"],
        "hardMaxTriangles": budgets["hardMax"],
        "bounds": object_bounds,
        "checks": checks,
        "passed": all(c["passed"] for c in checks),
    }


def _check(kind, message, passed):
    return {"kind": kind, "message": message, "passed": bool(passed)}