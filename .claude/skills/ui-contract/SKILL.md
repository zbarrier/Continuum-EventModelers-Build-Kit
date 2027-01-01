---
name: ui-contract
description: When handover is on (`run --handover`), publish the slice's UI contract - the grain method that the slice built and, only when it has an HTTP endpoint, the endpoint's OpenAPI operation - as its own `## UI Contract` section in the slice's MARKDOWN node in the feedback lane, which the slice export carries in `slice.json` `notes[]`, so the UI build kit finds the contract in one lookup. Called by build-state-view and build-state-change after the slice is built.
---

# UI Contract

The UI build kit builds the frontend against what the backend slice **actually exposes**. This skill
records that as a contract, one per slice, in a fixed, machine-findable place. It has two parts:

- **The grain**, always. Pages that run on the server call it directly.
- **The endpoint**'s OpenAPI operation, only when the slice has one. Pages that run in the browser call it.

> Invoke `connect` first if not already connected (`BOARD_ID`). Prefer `mcp__eventmodelers__*` tools;
> the REST equivalents are in `learn-eventmodelers-api`.
>
> **Override**: a build kit that needs a different contract shape or location ships its own
> `.claude/skills/ui-contract/SKILL.md`. The kit's copy replaces this one at install time (stack
> templates are applied after the shared skills). Callers only say "invoke `ui-contract`" — they never
> restate the format.

## When

**Only when handover is on** — the task request's `Handover: on|off` line (authoritative; the runner resolves `run --handover` over the project setting), else `"handover": true` in `.eventmodelers/config.json`. With handover **off/unset**, do nothing: publish no contract, write no `## UI Contract` section, and finish the slice as `Done` (Step 4). The contract exists only for the UI kit that picks up `Waiting` slices.

At the end of building a slice, **after** the grain method and the endpoint, if any, exist (so the contract describes what was
built, not the plan), before the final commit:

| Slice type | Contract kind |
|---|---|
| `STATE_VIEW` (READMODEL) | **read** — the query grain; `GET` if it has an endpoint |
| `STATE_CHANGE` (COMMAND) | **write** — the grain method of the command; `POST` if it has an endpoint |
| `AUTOMATION` | none — no UI counterpart, skip |

## Step 1 — Derive the contract from the code

Never copy from the plan — the contract describes what was built.

**The grain part.** Read the interface in `Abstractions` and the grain's rules, and fill in the fields that
`.claude/skills/build-state-change/references/ui-contract-from-openapi.md` lists.

**The endpoint part.** Skip it when the slice has no endpoint; the app then doesn't have to run. Otherwise it **is** the endpoint's OpenAPI 3 operation
(one path, one verb) — no second, hand-made shape:

1. **Use the source the stack names.** For this stack it is the OpenAPI document that `src/Helpdesk.API` generates. Take the
   operation from it as
   `.claude/skills/build-state-change/references/ui-contract-from-openapi.md` describes. Do not rewrite it.
2. **If the document isn't available, read the endpoint's code** (`src/Helpdesk.API/<Domain>/`) and write the equivalent OpenAPI operation:
   method, path, `parameters` (path / query / header), `requestBody` schema, and a response for the
   success status and for every error status the handler really returns.
3. **Trim to what a UI needs**: drop `tags`, internal notes and anything about storage or auth plumbing
   (keep `security` if set). Keep `summary`, `description`, parameter/field `example`s and the response
   descriptions — they carry the business meaning of each error status.

**Both parts**: cross-check against `slice.json`. The property names of the command or request body, and of the response, must equal the
command's / read model's `fields[]` (the ID in the grain's key or the path excepted). A mismatch is an implementation bug — fix the code, don't
publish a contract that disagrees with `slice.json`.

## Step 2 — Write the `## UI Contract` section into the slice's MARKDOWN node

1. **Find the node, creating whatever is missing** — never skip or fail because it doesn't exist yet:
   1. `get_board_outline { boardId, chapterId }` → locate the slice's column and the chapter's
      `feedback` lane. **No feedback lane** → create it: `add_lane { boardId, timelineId, lanes: [{ type: "feedback", label: "Notes" }] }`
      (returns the `laneId`; a feedback lane sorts after the spec lane automatically).
   2. Look for a `markdown` node in the feedback lane in the slice's column. **None** → create it with a
      `node:created` event through `submit_node_events` (not `place_element` / cell-drop):
      `{ "id": "<fresh uuid>", "eventType": "node:created", "nodeId": "<fresh uuid>", "chapterId": "<chapterId>",
      "cellId": "<feedbackRowId>-<columnId>", "meta": { "type": "MARKDOWN", "title": "<slice title>",
      "description": "## UI Contract\n\n…" } }` — the new node's body is just the section in the format of item 3 below.
2. **Upsert only the section** (skip the read when you just created the node): read the node once (`get_node`), then replace the text from the
   `## UI Contract` heading to the next `## ` heading (or end of file) — or append it when absent.
   Leave every other section untouched. Write back `meta.description` via a `node:changed` event
   (`submit_node_events`; the content lives in `description`, never `content`).
3. **Section format** — exactly this, so it can be extracted with a single match:

````markdown
## UI Contract

**READ** `ITicketDetailsGrain.GetDetailsAsync` — <one-line purpose>

```yaml grain-contract
interface: Helpdesk.Tickets.Abstractions.ReadModels.ITicketDetailsGrain
...
```

**Endpoint** `GET /tickets/{ticketId}`

```yaml ui-contract
/tickets/{ticketId}:
  get:
    summary: ...
    parameters: [...]
    responses: {...}
```
````

`**READ**` for a view, `**WRITE**` for a command. Without an endpoint, write the line `**Endpoint** none` and leave out the `ui-contract` block.

**Formatting is part of the contract.** The note renders as Markdown, so `meta.description` must contain
*real* line breaks — build the string with actual newlines (a multi-line string, or `\n` that the JSON
parser turns into a newline), never a single line and never a literal backslash-`n` in the stored text.
Blank line after the heading, blank line before and after the fenced block, the opening line of each block
and the closing ```` ``` ```` each on their own line, and the YAML keeps its indentation (2 spaces). After
the write, read the node back once (`get_node`) and check that `description` has multiple lines and no
literal `\n`; if it is flat, rewrite it before moving on.

The fenced blocks are the single source, with no restated table. `grain-contract` has the grain. `ui-contract` has the operation alone, keyed by its path — no
`openapi:`/`info:`/`servers:` wrapper.

## Step 3 — Nothing else to write

The board is the single source. The slice export (`fetch` / `get_slice_data`, full projection) carries
every MARKDOWN node of the slice's column as a plain string in `slice.json` `notes[]` (the
`outline` / `fields` / `specs` projections leave `notes` out). The UI build kit therefore needs no
extra file and no board call.

## Step 4 — Completion status: `Waiting` instead of `Done`

A slice with a UI is only finished once the UI kit has built its half. Whether this build kit hands
over is decided per run, in this order: the task request's `Handover: on|off` line (authoritative — the
runner resolves `run --handover` over the project setting), else `"handover": true` in
`.eventmodelers/config.json` (saved by `init --handover` / `eventmodelers config --handover on|off`).

- **On** — the build kit's "set the slice to `Done`" for a STATE_VIEW / STATE_CHANGE slice means
  **`Waiting`** instead: after the contract is published and the commit/merge succeeded. Where the build
  kit's prompt says to call `update-slice-status` (a queued task), set `Waiting` through it,
  mirrored in the local `index.json`. For a run-loop build (the task request names the slice), record it
  with `npx @eventmodelers/cli slice-status Waiting` — the run loop pushes it to the board; do not call
  `update-slice-status`. The UI kit claims `Waiting` slices and sets `Done` when its UI is built.
- **Off / unset** — nothing changes: `Done`.
- Automations and translations have no UI → always `Done`.

## How the UI build kit looks the contract up

1. In the slice's `slice.json`, take the `notes[]` entry that contains a `## UI Contract` heading.
   Ignore every other entry.
2. **A page on the server**: take the fenced block whose info string is `grain-contract`. It names the interface, key, method, response and errors.
3. **A page in the browser** (screen tagged `browserClient`): take the block whose info string is `ui-contract` — an OpenAPI operation keyed by its
   path: request = path/verb + `parameters` + `requestBody`, success = the 2xx `responses` entry, errors = every non-2xx entry.
   No such block → the slice has no endpoint, and the page can't be built.
4. Ignore the rest of the note.
5. No such entry → the backend slice isn't built yet, or the slice wasn't re-fetched since. Re-fetch once. If it is still absent, the UI build kit's
   `reading-the-slice.md` says what to do.

## Re-running

Idempotent: a rebuilt slice overwrites its own section; it never duplicates the
section and never touches other sections of the note.
