#!/usr/bin/env bash
# Run the client combat smoke tests headlessly. Exits 0 on success.
set -euo pipefail
cd "$(dirname "$0")/.."
godot --headless --path . --script res://tests/combat_smoke_test.gd
godot --headless --path . --script res://tests/animation_test.gd
godot --headless --path . --script res://tests/camera_test.gd
godot --headless --path . --script res://tests/minimap_test.gd
godot --headless --path . --script res://tests/chunk_test.gd
