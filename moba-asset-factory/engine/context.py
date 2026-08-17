"""Generation context: loads central config + Style Bible + asset spec.

Runs inside Blender's bundled Python (has no pip access), so it uses only the
standard library and bpy. All project values come from the repository files.
"""

import json
import os

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CONFIG_PATH = os.path.join(REPO, "moba-asset-factory", "config.json")
STYLE_BIBLE_PATH = os.path.join(REPO, "content", "style", "STYLE_BIBLE_V1.json")


class Context:
    def __init__(self):
        with open(CONFIG_PATH, "r", encoding="utf-8") as fh:
            self.config = json.load(fh)
        with open(STYLE_BIBLE_PATH, "r", encoding="utf-8") as fh:
            self.style = json.load(fh)

    @property
    def repo(self):
        return REPO

    def budgets(self, asset_type):
        style_budget = (self.style.get("budgets") or {}).get(asset_type, {})
        rules = (self.config.get("validationRules") or {}).get("maxTriangles", {})
        return {
            "target": style_budget.get("targetTriangles", rules.get(asset_type, 10000)),
            "hardMax": style_budget.get("hardMaxTriangles", rules.get(asset_type, 20000)),
        }

    def coordinate(self):
        return self.style.get("coordinate", {})


def load_style_bible(path=STYLE_BIBLE_PATH):
    with open(path, "r", encoding="utf-8") as fh:
        return json.load(fh)


def load_asset_spec(path):
    with open(path, "r", encoding="utf-8") as fh:
        return json.load(fh)


def write_report(path, report):
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=2)