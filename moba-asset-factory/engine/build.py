"""Main entry point executed by Blender headless.

Usage (from repo root):
  blender --background --python moba-asset-factory/engine/build.py -- <spec.json> <out_dir>

Reads the visual generation spec, builds the scene with reusable components,
exports GLB, renders preview, validates, and writes a report.json.
Exit code 0 only when validation passes.
"""

import argparse
import json
import os
import sys

_ENGINE = os.path.dirname(os.path.abspath(__file__))
if _ENGINE not in sys.path:
    sys.path.insert(0, _ENGINE)

import builder
import render_export
import validation
from context import Context, load_asset_spec, write_report


def main():
    # Blender passes its own args through sys.argv; only consume args after "--".
    tail = sys.argv
    if "--" in tail:
        tail = tail[tail.index("--") + 1:]
    parser = argparse.ArgumentParser()
    parser.add_argument("spec")
    parser.add_argument("out_dir")
    parser.add_argument("--preview", action="store_true", default=True)
    parser.add_argument("--skip-validate", action="store_true")
    args = parser.parse_args(tail)

    spec = load_asset_spec(args.spec)
    asset_type = spec.get("assetType")
    asset_id = spec.get("assetId")
    content_version = spec.get("contentVersion", 1)
    ctx = Context()

    root, meta = builder.build(spec)
    if root is None:
        print(f"ERROR: no geometry produced for {asset_type}:{asset_id}", file=sys.stderr)
        return 1

    glb_path = render_export.export_glb(args.out_dir, asset_id)

    preview_path = None
    if args.preview:
        preview_path = render_export.render_preview(args.out_dir, asset_id)

    report = {
        "assetId": asset_id,
        "assetType": asset_type,
        "contentVersion": content_version,
        "generationStatus": "generated",
        "glbPath": glb_path,
        "previewPath": preview_path,
        "blenderVersion": Context(),
    }
    report["blenderVersion"] = bpy_version()
    report["generatorVersion"] = "0.1.0"

    if not args.skip_validate:
        vresult = validation.validate_scene(asset_type)
        report["validation"] = vresult
        write_report(os.path.join(args.out_dir, "report.json"), report)
        print(f"REPORT: {json.dumps(report, indent=2)}")
        return 0 if vresult["passed"] else 2

    write_report(os.path.join(args.out_dir, "report.json"), report)
    print(f"REPORT: {json.dumps(report, indent=2)}")
    return 0


def bpy_version():
    import bpy
    return bpy.app.version_string


if __name__ == "__main__":
    sys.exit(main())