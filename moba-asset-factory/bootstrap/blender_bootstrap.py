#!/usr/bin/env python3
"""Blender bootstrap for the MOBA 3D Asset Factory.

Detects an existing Blender, installs it when missing (brew cask preferred),
pins the version in config, and runs a headless health check.

Usage:
  blender_bootstrap.py check                # detect + health check
  blender_bootstrap.py install              # install if missing
  blender_bootstrap.py install --force      # reinstall
  blender_bootstrap.py version              # print resolved version
"""

import json
import os
import shutil
import subprocess
import sys
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CONFIG_PATH = os.path.join(REPO, "moba-asset-factory", "config.json")


def repo_root():
    return REPO


def load_config():
    with open(CONFIG_PATH, "r", encoding="utf-8") as fh:
        return json.load(fh)


def save_config(cfg):
    with open(CONFIG_PATH, "w", encoding="utf-8") as fh:
        json.dump(cfg, fh, indent=2)
        fh.write("\n")


def candidate_paths(cfg):
    exe = (cfg.get("blender") or {}).get("executable") or "blender"
    return [
        exe,
        "/Applications/Blender.app/Contents/MacOS/Blender",
        os.path.expanduser("~/Applications/Blender.app/Contents/MacOS/Blender"),
        "/usr/local/bin/blender",
        "/opt/homebrew/bin/blender",
    ]


def find_blender(cfg):
    for cand in candidate_paths(cfg):
        path = shutil.which(cand) if "/" not in cand else (cand if os.path.exists(cand) else None)
        if path:
            return path
    return None


def blender_version(exe):
    try:
        out = subprocess.run(
            [exe, "--version"], capture_output=True, text=True, timeout=60
        ).stdout
        line = out.splitlines()[0] if out else ""
        # e.g. "Blender 4.2.0 (hash ...)" -> 4.2.0
        for token in line.split():
            if token[0].isdigit() and "." in token:
                return token.split(" ")[0]
    except Exception:
        return None
    return None


def meets_minimum(version, minimum):
    def num(v):
        try:
            return tuple(int(x) for x in v.split(".")[:3])
        except Exception:
            return (0,)

    return num(version) >= num(minimum)


def health_check(exe):
    """Run Blender headless with a trivial script; confirm exit 0."""
    probe = os.path.join(HERE, "_probe.py")
    with open(probe, "w", encoding="utf-8") as fh:
        fh.write("import bpy\nprint('HEALTH_OK', bpy.app.version_string)\n")
    try:
        out = subprocess.run(
            [exe, "--background", "--python", probe],
            capture_output=True, text=True, timeout=180,
        )
        ok = out.returncode == 0 and "HEALTH_OK" in out.stdout
        return ok, (out.stdout + out.stderr).strip()
    finally:
        if os.path.exists(probe):
            os.remove(probe)


def install(cfg, force):
    method = (cfg.get("blender") or {}).get("installMethod", "brew")
    if shutil.which("brew"):
        cmd = ["brew", "install", "--cask", "blender"]
        if force:
            cmd = ["brew", "reinstall", "--cask", "blender"]
        print(f"[bootstrap] running: {' '.join(cmd)}")
        proc = subprocess.run(cmd)
        if proc.returncode != 0:
            return False
        return True
    print("[bootstrap] brew not found; manual install required")
    return False


def main():
    action = sys.argv[1] if len(sys.argv) > 1 else "check"
    force = "--force" in sys.argv

    cfg = load_config()

    if action == "version":
        exe = find_blender(cfg)
        if not exe:
            print("Blender not found")
            return 1
        v = blender_version(exe)
        print(v or "unknown")
        return 0

    if action == "install":
        exe = find_blender(cfg)
        if exe and not force:
            print(f"[bootstrap] Blender already at {exe}")
            return 0
        if not install(cfg, force):
            print("[bootstrap] install failed. Download Blender from https://www.blender.org/download/")
            return 1
        exe = find_blender(cfg)
        cfg.setdefault("blender", {})["executable"] = exe or "blender"
        cfg["blender"]["version"] = blender_version(exe) if exe else cfg["blender"]["version"]
        cfg["blender"]["installMethod"] = "brew"
        save_config(cfg)
        print(f"[bootstrap] installed at {exe}")
        return 0

    # default: check
    exe = find_blender(cfg)
    if not exe:
        print("[bootstrap] Blender not found. Run: python3 moba-asset-factory/bootstrap/blender_bootstrap.py install")
        return 1
    v = blender_version(exe)
    minv = (cfg.get("blender") or {}).get("minimumVersion", "0")
    if v and not meets_minimum(v, minv):
        print(f"[bootstrap] Blender {v} < required minimum {minv}")
        return 1
    ok, output = health_check(exe)
    if not ok:
        print(f"[bootstrap] health check FAILED at {exe}\n{output}")
        return 1
    print(f"[bootstrap] OK blender={exe} version={v or 'unknown'}")
    cfg.setdefault("blender", {})["executable"] = exe
    cfg["blender"]["version"] = v or cfg["blender"]["version"]
    save_config(cfg)
    return 0


if __name__ == "__main__":
    sys.exit(main())