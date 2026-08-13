# moba-tools

Content CLI and factory tooling for the 5v5 MOBA. C# / .NET 10.

## Commands

```
dotnet run --project src/Moba.Tools -- validate   # validate DSL content + references
dotnet run --project src/Moba.Tools -- prompts    # resolve Meshy prompt templates from content
dotnet run --project src/Moba.Tools -- assets     # check GLB references/naming/format/budgets
dotnet run --project src/Moba.Tools -- docs       # regenerate gameplay docs from content
```

- `validate` — reuses the server `ContentLoader`/`ContentValidator`; exits non-zero
  on any issue. Gates CI.
- `prompts` — resolves every `ai/prompts/*.md` `{{placeholder}}` from the DSL into
  ready-to-paste Meshy prompts (hero/minion/tower/item). No unresolved placeholders.
- `assets` — checks each content unit's model reference: `assets/` prefix, `.glb`
  extension, lowercase_snake_case path, and file existence. Item models are optional
  (schema allows `null`). Also parses GLB triangle counts against style-bible budgets.
- `docs` — regenerates `docs/gameplay/{heroes,abilities,items}.md` tables from content.
  CI fails if the docs are stale (`git diff --exit-code`).

## Layout

```
src/Moba.Tools/
  Program.cs          CLI dispatch (validate/prompts/assets/docs)
  PromptGenerator.cs  Meshy template resolution from DSL + role mapping
  AssetValidator.cs   GLB reference/name/budget validation, GLB parser
  DocsGenerator.cs    markdown table generation from content
tests/Moba.Tools.Tests/
  ToolsTests.cs       prompt, asset, docs tests (10)
```

## Test

```
dotnet test MobaTools.slnx
```
