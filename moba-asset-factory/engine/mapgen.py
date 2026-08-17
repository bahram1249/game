"""Modular map environment builder.

Generates a playable-looking map GLB FROM the map DSL: ground plane, lane roads,
tower sockets (with tier-sized plinths), base platforms at spawn points, jungle
camp anchor markers. Everything is positioned from the map's gameplay data so a
second map is content-only.

Spec:
  {
    "assetType": "map",
    "assetId": "map_classic_3_lane",
    "visual": {
      "mapSize": { "width": 56, "depth": 56 },
      "lanePaths": [ "top:-24,-24|...", ... ],
      "spawnPoints": [ "team_blue_base:-24,-24", ... ],
      "towerSockets": [ "top_outer_blue:-16,-16", ... ],
      "jungleSpawns": [ "camp_wolves_v1:top_jungle_blue:-8,-8:blue", ... ]
    }
  }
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


def build_map_chunk(visual, chunk):
    """Build a single modular map chunk (base/lane/jungle/river etc).

    Returns a root empty object at the chunk's world origin. The chunk is a
    self-contained ground plate + region-appropriate details, so adjacent
    chunks tile seamlessly (0,0 origin; size-aligned).
    """
    x0, z0 = 0.0, 0.0
    if isinstance(chunk.get("origin"), dict):
        o = chunk["origin"]
        x0 = float(o.get("x", 0.0))
        z0 = float(o.get("z", 0.0))
    size = float(chunk.get("size", 30.0))
    region = chunk.get("regionType", "decorative_chunk")

    root = bpy.data.objects.new(f"chunk_{chunk.get('id','chunk')}", None)
    bpy.context.collection.objects.link(root)
    root.location = (x0, z0, 0.0)
    mats = material_factory("blue")

    # Chunk ground plate (local 0..size, so tiles align; origin placed at world origin).
    plate = prim.make_box("chunk_ground", size=(size, 0.3, size), y_offset=0.0)
    plate.parent = root
    plate.location = (size / 2.0, size / 2.0, -0.15)
    prim.apply_material(plate, mats["stone"])

    if region in ("lane_chunk",):
        # lane strip down the chunk center (modular lane tile)
        lane = prim.make_box("chunk_lane", size=(size, 0.08, 6.0), y_offset=0.0)
        lane.parent = root
        lane.location = (size / 2.0, size / 2.0, 0.0)
        prim.apply_material(lane, mats["cloth"])
    elif region in ("river_chunk",):
        # river band across the chunk
        from materials import make_material
        river = prim.make_box("chunk_river", size=(size, 0.06, 8.0), y_offset=0.0)
        river.parent = root
        river.location = (size / 2.0, size / 2.0, 0.0)
        prim.apply_material(river, make_material("water", (0.2, 0.5, 0.8, 1.0), 0.2, 0.0))
    elif region in ("base_chunk",):
        # base platform
        platform = prim.make_box("chunk_base", size=(size * 0.5, 0.5, size * 0.5), y_offset=0.0)
        platform.parent = root
        platform.location = (size * 0.5, size * 0.5, 0.25)
        prim.apply_material(platform, mats["stone"])
    elif region in ("jungle_chunk",):
        # jungle floor tint + few rocks
        from materials import make_material
        floor = prim.make_box("chunk_jungle_floor", size=(size, 0.06, size), y_offset=0.0)
        floor.parent = root
        floor.location = (size / 2.0, size / 2.0, 0.0)
        prim.apply_material(floor, make_material("jungle_floor", (0.16, 0.4, 0.2, 1.0), 0.8, 0.0))
        for i in range(3):
            rock = prim.make_sphere(f"chunk_rock_{i}", radius=0.5, segments=5, rings=4)
            rock.parent = root
            rock.location = (3.0 + i * 9.0, 4.0 + (i * 7) % 20, 0.5)
            prim.apply_material(rock, mats["stone"])
    return root


def build_map(visual):
    """Build the map environment from a visual spec. Returns root empty object."""
    root = bpy.data.objects.new("map_environment", None)
    bpy.context.collection.objects.link(root)
    root.location = (0.0, 0.0, 0.0)

    mats = material_factory("blue")
    map_size = visual.get("mapSize", {"width": 56.0, "depth": 56.0})
    width = float(map_size.get("width", 56.0))
    depth = float(map_size.get("depth", 56.0))

    # Ground plane (raised slightly so nothing z-fights; origin at map center).
    ground = prim.make_box("ground", size=(width, 0.4, depth), y_offset=0.0)
    ground.parent = root
    ground.location = (0, 0, -0.2)
    prim.apply_material(ground, mats["stone"])

    # Lane roads (from lanePaths; "top:x,z|x,z|..."). One low strip per lane.
    lane_color = mats["cloth"]
    for lane_str in visual.get("lanePaths", []):
        parts = str(lane_str).split(":")
        if len(parts) != 2:
            continue
        lane_name = parts[0]
        coords = parts[1].split("|")
        points = []
        for c in coords:
            xy = c.split(",")
            if len(xy) == 2:
                try:
                    points.append((float(xy[0]), float(xy[1])))
                except ValueError:
                    pass
        if not points:
            continue
        _build_lane_road(root, lane_name, points, lane_color)

    # Tower sockets: plinth + tier marker.
    for socket_str in visual.get("towerSockets", []):
        parts = str(socket_str).split(":")
        if len(parts) != 2:
            continue
        socket_name = parts[0]
        xy = parts[1].split(",")
        if len(xy) != 2:
            continue
        try:
            x, z = float(xy[0]), float(xy[1])
        except ValueError:
            continue
        tier = "inner" if "inner" in socket_name else ("base" if "base" in socket_name else "outer")
        faction = "blue" if socket_name.endswith("_blue") else "red"
        _build_tower_socket(root, socket_name, (x, z), tier, faction)

    # Base platforms at spawn points.
    for spawn_str in visual.get("spawnPoints", []):
        parts = str(spawn_str).split(":")
        if len(parts) != 2:
            continue
        name = parts[0]
        xy = parts[1].split(",")
        if len(xy) != 2:
            continue
        try:
            x, z = float(xy[0]), float(xy[1])
        except ValueError:
            continue
        faction = "blue" if "blue" in name else "red"
        _build_base_platform(root, name, (x, z), faction)

    # Jungle camp anchor markers.
    for js in visual.get("jungleSpawns", []):
        parts = str(js).split(":")
        if len(parts) < 3:
            continue
        xy = parts[2].split(",")
        if len(xy) != 2:
            continue
        try:
            x, z = float(xy[0]), float(xy[1])
        except ValueError:
            continue
        _build_jungle_marker(root, parts[1], (x, z))

    return root


def _build_lane_road(root, lane_name, points, material):
    """A thin lane strip following a polyline. Uses one box per segment."""
    for i in range(len(points) - 1):
        (x1, z1), (x2, z2) = points[i], points[i + 1]
        dx, dz = x2 - x1, z2 - z1
        length = (dx * dx + dz * dz) ** 0.5
        if length < 0.001:
            continue
        seg = prim.make_box(f"lane_{lane_name}_{i}", size=(2.4, 0.06, length), y_offset=0.0)
        seg.parent = root
        cx, cz = (x1 + x2) / 2, (z1 + z2) / 2
        seg.location = (cx, cz, 0.0)
        # rotate around Y so the box's Z (depth) aligns with segment direction
        import math
        ang = math.atan2(dx, dz)
        seg.rotation_euler = (0, 0, ang)
        prim.apply_material(seg, material)


def _build_tower_socket(root, name, pos, tier, faction):
    x, z = pos
    spec = SCALE.tier(tier)
    plinth = prim.make_cylinder(f"socket_{name}", radius=spec["width"] * 0.7, height=0.25, segments=16)
    plinth.parent = root
    plinth.location = (x, z, 0.125)
    mats = material_factory(faction)
    prim.apply_material(plinth, mats["stone"])
    ring = prim.make_torus(f"socket_ring_{name}", major_radius=spec["width"] * 0.72, minor_radius=0.05,
                           segments=16, rings=8)
    ring.parent = root
    ring.location = (x, z, 0.26)
    prim.apply_material(ring, mats["secondary"])


def _build_base_platform(root, name, pos, faction):
    x, z = pos
    plat = prim.make_box(f"base_{name}", size=(SCALE.base_width, 0.8, SCALE.base_depth), y_offset=0.0)
    plat.parent = root
    plat.location = (x, z, 0.4)
    mats = material_factory(faction)
    prim.apply_material(plat, mats["stone"])


def _build_jungle_marker(root, name, pos):
    x, z = pos
    marker = prim.make_cylinder(f"jungle_{name}", radius=0.5, height=0.1, segments=10)
    marker.parent = root
    marker.location = (x, z, 0.05)
    from materials import make_material
    prim.apply_material(marker, make_material(f"jungle_{name}", (0.2, 0.5, 0.2, 1.0), 0.8, 0.0))