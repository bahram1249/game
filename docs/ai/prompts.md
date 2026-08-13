# AI Prompts

- `MASTER_MOBA_PROJECT_AGENT_PROMPT.json` — bootstrap prompt
- `CONTENT_FACTORY_AGENT_PROMPT.json` — content factory operator
- `ai/prompts/*.md` — Meshy template per asset type (hero, minion, tower, item,
  base, map_structure, map_prop), with `{{placeholders}}`

## Resolving prompts

`moba-tools prompts` fills every `{{placeholder}}` from the DSL + style bible and
prints ready-to-paste Meshy prompts:

```
cd moba-tools
dotnet run --project src/Moba.Tools -- prompts
```

Resolved prompts inherit the Style Bible, the asset template and the asset contract
(no unresolved placeholders, never invent style).
