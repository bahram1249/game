"""Reusable geometry primitives for the MOBA asset factory.

Every primitive returns the created bpy object. All builders compose these rather
than writing one-off mesh loops. Coordinates follow the Style Bible:
1 unit = 1 m, Y up, forward -Z, origin at ground-contact center.
"""

import bpy
from mathutils import Euler

import sys
import os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from context import Context


def _ctx():
    return Context()


def clear_scene():
    """Remove all objects and data blocks for a deterministic build."""
    if bpy.context.collection is not None:
        for obj in list(bpy.context.collection.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
    for block in list(bpy.data.meshes):
        bpy.data.meshes.remove(block)
    for block in list(bpy.data.materials):
        bpy.data.materials.remove(block)


def _link(obj):
    bpy.context.collection.objects.link(obj)
    return obj


def make_box(name, size=(1.0, 1.0, 1.0), position=(0.0, 0.0, 0.0), y_offset=0.0):
    w, h, d = size
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (w, d, h)
    obj.location = (position[0], position[2], position[1] + y_offset)
    obj.data.name = f"{name}_mesh"
    return obj


def make_cylinder(name, radius=1.0, height=1.0, segments=16, position=(0.0, 0.0), y_offset=0.0, top_bottom="BOTH"):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=segments, radius=radius, depth=height, enter_editmode=False
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.location = (position[0], position[1], y_offset + height / 2.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)
    obj.data.name = f"{name}_mesh"
    if top_bottom in ("NONE", "NONE"):
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.delete(type="FACE")
        bpy.ops.object.mode_set(mode="OBJECT")
    return obj


def make_capsule(name, radius=1.0, height=1.0, segments=12, rings=8, position=(0.0, 0.0), y_offset=0.0):
    """Vertical capsule: cylinder + sphere caps, origin at ground contact.

    The returned object wraps three children so the mesh is still one exportable
    node; total triangles stay low (cylinder + 2 sphere caps).
    """
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=segments, radius=radius, depth=height, enter_editmode=False
    )
    cyl = bpy.context.active_object
    cyl.name = f"{name}_cyl"
    cyl.location = (position[0], position[1], y_offset + height / 2.0)
    cyl.data.name = f"{name}_cyl_mesh"

    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=radius, enter_editmode=False
    )
    cap_bottom = bpy.context.active_object
    cap_bottom.name = f"{name}_cap_bottom"
    cap_bottom.location = (position[0], position[1], y_offset)
    cap_bottom.data.name = f"{name}_cap_bottom_mesh"

    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=radius, enter_editmode=False
    )
    cap_top = bpy.context.active_object
    cap_top.name = f"{name}_cap_top"
    cap_top.location = (position[0], position[1], y_offset + height)
    cap_top.data.name = f"{name}_cap_top_mesh"

    empty = bpy.data.objects.new(name, None)
    empty.location = (position[0], position[1], y_offset)
    bpy.context.collection.objects.link(empty)
    for child in (cyl, cap_bottom, cap_top):
        child.parent = empty
    return empty


def make_cone(name, radius=1.0, height=1.0, segments=16, position=(0.0, 0.0), y_offset=0.0):
    bpy.ops.mesh.primitive_cone_add(
        vertices=segments, radius1=radius, radius2=0.0, depth=height, enter_editmode=False
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.location = (position[0], position[1], y_offset + height / 2.0)
    obj.data.name = f"{name}_mesh"
    return obj


def make_sphere(name, radius=1.0, segments=16, rings=12, position=(0.0, 0.0, 0.0), y_offset=0.0):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, radius=radius, enter_editmode=False
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.location = (position[0], position[2], position[1] + y_offset)
    obj.data.name = f"{name}_mesh"
    return obj


def make_plane(name, size=1.0, position=(0.0, 0.0), y_offset=0.0):
    bpy.ops.mesh.primitive_plane_add(size=1.0)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (size, size, 1.0)
    obj.location = (position[0], position[1], y_offset)
    obj.data.name = f"{name}_mesh"
    return obj


def make_torus(name, major_radius=1.0, minor_radius=0.2, segments=24, rings=12, position=(0.0, 0.0, 0.0), y_offset=0.0, orientation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_radius, minor_radius=minor_radius,
        major_segments=segments, minor_segments=rings,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.rotation_euler = Euler((orientation[0], orientation[1], orientation[2]))
    obj.location = (position[0], position[2], position[1] + y_offset)
    obj.data.name = f"{name}_mesh"
    return obj


def apply_material(obj, material):
    if obj.data is None or len(obj.data.materials) == 0:
        obj.data.materials.append(material)
    else:
        obj.data.materials[0] = material


def count_triangles(obj):
    """Return triangle count for a mesh object."""
    if obj.data is None or obj.data.polygons is None:
        return 0
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)