#!/usr/bin/env bash
# Migrate a generated, validated asset into the runtime content/assets/ tree,
# replacing the placeholder GLB only after validation passes.
# Usage: moba-asset-factory/scripts/migrate_placeholder.sh <type> <id>
#   e.g. migrate_placeholder.sh hero hero_fire_mage
set -euo pipefail
cd "$(dirname "$0")/../.."

TYPE="$1"
ID="$2"
SRC="moba-asset-factory/output/$TYPE/$ID/model.glb"
# DSL assets.model is relative to content/ (e.g. "assets/heroes/fire_mage/model.glb")
CONTENT="content"

# find runtime path from the DSL entity's assets.model
MODEL_PATH=$(python3 - "$TYPE" "$ID" <<'PY'
import json, sys, glob
t, i = sys.argv[1], sys.argv[2]
for f in glob.glob("content/examples/*.json"):
    d = json.load(open(f))
    if d.get("type") == t and d.get("id") == i:
        m = (d.get("assets") or {}).get("model")
        if m: print(m.lstrip("/")); sys.exit(0)
sys.exit(1)
PY
)

if [ -z "$MODEL_PATH" ]; then
  echo "error: no assets.model path for $TYPE:$ID in DSL"
  exit 1
fi
if [ ! -f "$SRC" ]; then
  echo "error: generated GLB missing: $SRC (run asset generate first)"
  exit 1
fi

# ensure validation passed
python3 - "$TYPE" "$ID" <<'PY'
import json, sys
t, i = sys.argv[1], sys.argv[2]
reg = json.load(open("moba-asset-factory/registry/manifest.json"))
entry = reg.get("assets", {}).get(i)
if not entry or entry.get("validationStatus") != "approved":
    sys.exit("error: %s:%s not approved — run asset generate + validate first" % (t, i))
PY

mkdir -p "$(dirname "$CONTENT/$MODEL_PATH")"
cp "$SRC" "$CONTENT/$MODEL_PATH"
echo "migrated $TYPE:$ID -> $CONTENT/$MODEL_PATH"
