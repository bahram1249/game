# Asset Contract

GLB canonical; validate format, scale, axes, triangles, textures, materials, naming,
rig and references.

## Placeholder assets (current state)

`content/assets/manifest.json` records 12 CC0 placeholder GLBs downloaded from
`KhronosGroup/glTF-Sample-Assets`. These keep the game renderable until Meshy
assets are generated. They are NOT final:

| asset path | source model | license |
| --- | --- | --- |
| assets/heroes/fire_mage/model.glb | Fox | CC0 |
| assets/heroes/iron_guardian/model.glb | BarramundiFish | CC0 |
| assets/heroes/blade_dancer/model.glb | Corset | CC0 |
| assets/heroes/shadow_blade/model.glb | AntiqueCamera | CC0 |
| assets/heroes/arcane_archer/model.glb | BoomBox | CC0 |
| assets/minions/melee_v1/model.glb | ToyCar | CC0 |
| assets/minions/ranged_v1/model.glb | Lantern | CC0 |
| assets/minions/siege_v1/model.glb | WaterBottle | CC0 |
| assets/towers/outer_v1/model.glb | NormalTangentTest | CC0 |
| assets/towers/inner_v1/model.glb | Avocado | CC0 |
| assets/towers/base_v1/model.glb | DirectionalLight | CC0 |
| assets/maps/classic_3_lane/environment.glb | DirectionalLight | CC0 |

`moba-tools assets` verifies every DSL `assets/...` reference resolves to an existing,
lowercase_snake_case `.glb`. These placeholders exceed style-bible triangle budgets;
final Meshy assets must satisfy the budgets in `content/style/STYLE_BIBLE_V1.json`.

## Rules

- Runtime format: GLB
- Names: lowercase_snake_case, no spaces
- No watermarks/logos/unintended text, no external texture links, no secrets
- Asset metadata must contain: assetId, assetType, styleRef, templateRef, version,
  source, validationStatus, runtimePath, generation metadata
- Visual assets must NOT encode gameplay truth

## Replacing with Meshy

Track how many are still placeholders:

```
cd moba-tools && dotnet run --project src/Moba.Tools -- assets --placeholders
# e.g. "placeholder (unapproved) assets=12"
```

Swap workflow per asset:

1. `cd moba-tools && dotnet run --project src/Moba.Tools -- prompts` → 15 ready prompts
   (one per hero/minion/tower/item; also `ai/prompts/*.md` templates)
2. Generate in Meshy (Image-to-3D preferred for heroes), download GLB
3. Validate the GLB against style-bible budgets: `moba-tools assets` + triangle
   budget checks (hero ≤ 40k, minion ≤ 14k, tower ≤ 22k, item ≤ 6k tris)
4. Overwrite the path in `content/assets/...` (lowercase_snake_case, 1m scale,
   Y-up, −Z forward)
5. Set `validationStatus: "approved"` in `content/assets/manifest.json`
6. Re-run `moba-tools assets --placeholders` (count should drop) + `moba-tools docs`
7. Re-sync to `moba-game-client/content/assets/` and rebuild the APK

Note: this repository contains no Meshy API key; actual generation happens on
meshy.ai with the generated prompts. The validator keeps placeholder swaps
trackable until all 12 are approved.
