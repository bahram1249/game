"""Builder dispatcher: reads a visual generation spec and builds the scene.

The spec is the distilled, DSL-derived build plan:
  {
    "assetType": "hero",
    "assetId": "hero_fire_mage",
    "template": "HERO_TEMPLATE_V1",
    "styleRef": "MOBA_FANTASY_V1",
    "faction": "blue",
    "visual": { ... builder-specific params ... }
  }
"""

import os
import sys
_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import bpy
import primitives as prim
from context import Context
import humanoid
import architecture
import items
import abilities
import mapgen
import quality


def build(spec):
    """Build scene objects for a spec. Returns (root_obj, report_meta)."""
    root, meta = _build_inner(spec)
    if root is not None:
        quality.apply_quality(root, spec.get("assetType"))
    return root, meta


def _build_inner(spec):
    """Build scene objects for a spec. Returns (root_obj, report_meta)."""
    _ctx = Context()
    prim.clear_scene()
    asset_type = spec.get("assetType")
    faction = spec.get("faction", "blue")
    visual = spec.get("visual", {})
    scale_step = float(visual.get("scaleStep", 1.0))

    if asset_type == "hero":
        root = humanoid.build_humanoid(scale_step, _materials(faction), pose="A", faction=faction)
        weapon = visual.get("weapon", "none")
        if weapon != "none":
            humanoid.add_weapon(root, weapon, faction, scale_step)
        headwear = visual.get("headwear", "hood")
        if headwear != "none":
            humanoid.add_helmet_or_hood(root, headwear, faction)
        animated = _rig_and_animate(root)
        return root, {"animated": animated}

    if asset_type == "minion":
        root = humanoid.build_humanoid(scale_step * 0.85, _materials(faction), pose="A", faction=faction)
        weapon = visual.get("weapon", "none")
        if weapon != "none":
            humanoid.add_weapon(root, weapon, faction, scale_step * 0.85)
        animated = _rig_and_animate(root)
        return root, {"animated": animated}

    if asset_type == "tower":
        tier = visual.get("tier", "outer")
        return architecture.build_tower(tier, faction), {}

    if asset_type == "base":
        return architecture.build_base(faction), {}

    if asset_type == "prop":
        return architecture.build_prop(visual.get("propType", "rock"), faction, scale_step), {}

    if asset_type == "item":
        return items.build_item(visual.get("category", "attack"), faction), {}

    if asset_type == "monster":
        return items.build_monster(visual.get("campType", "wolves")), {}

    if asset_type == "ability":
        # The spec carries the distilled visual params; rebuild an ability dict
        # with the needed fields for the visual builder.
        ability = {
            "id": spec.get("assetId", "ability"),
            "targeting": visual.get("targeting", "self"),
            "radius": visual.get("radius", 0.0),
            "effects": visual.get("effects", []),
        }
        return abilities.build_ability(ability), {}

    if asset_type == "map":
        return mapgen.build_map(visual), {}

    if asset_type == "map_chunk":
        chunk = visual.get("chunk", {})
        return mapgen.build_map_chunk(visual, chunk), {}

    raise ValueError(f"unsupported assetType {asset_type}")


def _materials(faction):
    from materials import factory
    return factory(faction)


def _rig_and_animate(root):
    """Find the armature child and create semantic actions. Returns list of names."""
    import animation
    for child in bpy.data.objects:
        if child.parent is root and child.type == "ARMATURE":
            return animation.create_semantic_animations(child)
    return []