# AI Agents

Logical roles: architect, gameplay, DSL, art director, Meshy, validator, client,
server, QA, docs.

## Agent prompts

- `ai/agents/MASTER_MOBA_PROJECT_AGENT_PROMPT.json` — project bootstrap agent
- `ai/agents/CONTENT_FACTORY_AGENT_PROMPT.json` — content factory operator that
  drives `moba-tools`: validate → prompts → assets → docs

## Content factory flow (Phase 7)

```
request -> DSL edit -> moba-tools validate -> moba-tools prompts -> Meshy
-> GLB -> moba-tools assets -> moba-tools docs -> client/server tests
```

The content factory agent never invents style, never edits generated docs by hand,
and never claims unrun tests.
