# Blender Setup

Blender is the headless procedural generation engine for the MOBA 3D Asset
Factory. It is never opened in the GUI during generation.

## Current install (this machine)

- Version: **Blender 5.2.0 LTS**
- Path: `/Applications/Blender/Blender.app/Contents/MacOS/Blender`
- Pinned in `moba-asset-factory/config.json` (`blender.version`,
  `blender.executable`).
- Install method: manual DMG copy (Homebrew cask was unreliable on a full disk).

## Health check

```
python3 moba-asset-factory/bootstrap/blender_bootstrap.py check
# or via the CLI:
dotnet run --project moba-tools/src/Moba.Tools -- asset blender check
```

Expected output: `[bootstrap] OK blender=<path> version=5.2.0`

## Install (fresh machine)

```
python3 moba-asset-factory/bootstrap/blender_bootstrap.py install
# or:
dotnet run --project moba-tools/src/Moba.Tools -- asset blender install
```

The bootstrap:
1. Detects Blender on PATH and in `/Applications`.
2. If missing and `brew` is present, tries `brew install --cask blender`.
3. Falls back to a manual download + copy (see below).
4. Runs a headless probe script and confirms exit 0.
5. Pins the resolved path/version into `config.json`.

### Manual DMG install (macOS)

1. Download the official DMG:
   `https://download.blender.org/release/Blender5.2/blender-5.2.0-macos-arm64.dmg`
   (match your arch: arm64 for Apple Silicon).
2. `hdiutil attach <file>.dmg -nobrowse`
3. `mkdir -p /Applications/Blender && ditto /Volumes/Blender/Blender.app /Applications/Blender/Blender.app`
4. `hdiutil detach /Volumes/Blender`
5. Update `moba-asset-factory/config.json` `blender.executable` if the path differs.
6. Run `asset blender check`.

## Requirements

- Headless `--background --python` execution (used by every generation).
- No GUI automation, no manual project creation, no manual GLB import/export.
- Minimum supported version: 3.6 (glTF exporter + EEVEE; validation tuned for 5.x).
