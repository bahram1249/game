#!/usr/bin/env bash
# Regenerate every DSL entity that has a visual spec through Blender.
# Usage: moba-asset-factory/scripts/generate_all.sh [type]
set -euo pipefail
cd "$(dirname "$0")/../.."

TOOLS="dotnet run --project moba-tools/src/Moba.Tools -- asset generate"
TYPE="${1:-}"

# Derive a type:list of DSL entities from content/examples
entities=$(ls content/examples/*.json 2>/dev/null | sed 's/.*\///; s/\.json$//' | grep -E '^(hero|minion|tower|item|monster)_' || true)

count=0
for full in $entities; do
  t="${full%%_*}"
  if [ -n "$TYPE" ] && [ "$t" != "$TYPE" ]; then
    continue
  fi
  echo "=== $full ==="
  if $TOOLS "$t" "$full" >/tmp/moba_gen_one.log 2>&1; then
    echo "  OK"
  else
    echo "  FAIL (see /tmp/moba_gen_one.log)"
    tail -5 /tmp/moba_gen_one.log
  fi
  count=$((count + 1))
done
echo "processed $count entities"
