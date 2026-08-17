"""Centralized project scale definitions.

All generated geometry uses these heights/dimensions so hero, minion, tower, item
and prop proportions are consistent. Matches STYLE_BIBLE coordinates
(1 unit = 1 m, Y up) and Godot's runtime normalization target (~1.8 m hero).
"""


class Scale:
    hero_height = 1.8
    minion_height = 1.4
    tower_height = 3.2
    base_width = 8.0
    base_depth = 8.0
    item_scale = 0.5
    prop_scale = 1.0
    weapon_scale = 1.0

    # humanoid segments (fractions of hero_height)
    torso_center = 1.20
    shoulders = 1.48
    hip = 1.00
    knee = 0.55
    ankle = 0.12

    # tower tiers
    tower_tiers = {
        "outer": {"height": 2.6, "width": 2.0},
        "inner": {"height": 3.2, "width": 2.4},
        "base": {"height": 3.2, "width": 2.8},
    }

    def tier(self, name):
        return self.tower_tiers.get(name, self.tower_tiers["outer"])


SCALE = Scale()