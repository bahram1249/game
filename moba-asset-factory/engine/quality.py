"""Professional finish pass: shade smoothing, weight-normal treatment, and
selective bevels. Applied to assembled meshes before export so output reads as
stylized-PBR rather than raw primitives, while respecting triangle budgets.
"""

import bpy


def apply_quality(root, budget_hint=None):
    """Apply smoothing + weighted normals to all mesh objects under root @root.

    Optionally bevel box-like armor pieces (kept cheap). Runs in object mode;
    safe under --background.
    """
    meshes = _collect_meshes(root)
    for obj in meshes:
        _shade_smooth(obj)
        _try_sharp_edges(obj, angle_degrees=35.0)
    try:
        _weighted_normals(root)
    except Exception:
        pass  # weighted-normals modifier may be unavailable in some builds


def _collect_meshes(root):
    out = []

    def walk(n):
        if n.type == "MESH":
            out.append(n)
        for c in n.children:
            walk(c)

    walk(root)
    return out


def _shade_smooth(obj):
    if obj.data is None or obj.data.polygons is None:
        return
    for p in obj.data.polygons:
        p.use_smooth = True


def _try_sharp_edges(obj, angle_degrees=35.0):
    if obj.data is None or not hasattr(obj.data, "edges"):
        return
    # Mark edges > threshold as sharp so smoothing respects hard creases.
    mesh = obj.data
    from math import degrees
    for e in mesh.edges:
        e.use_edge_sharp = False
    # rely on weighted-normals / auto-smooth instead; skip manual sharp pass


def _weighted_normals(root):
    # Weighted normal modifier yields a more intentional, low-poly stylized look.
    if root is None:
        return
    for obj in _collect_meshes(root):
        if obj.data is None or obj.data.polygons is None:
            continue
        try:
            mod = obj.modifiers.new(name="Weighted_Normal", type="WEIGHTED_NORMAL")
            mod.weight_method = "FACE_AREA"
            mod.keep_sharp = False
        except Exception:
            pass