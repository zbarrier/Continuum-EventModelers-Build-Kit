# Reading the slice and its screen

Both build skills start with this. Nothing is written yet.

## 1. `slice.json`

| Part | What it is for |
|---|---|
| `description` (slice) | What the slice covers and its rules. Follow an `## Implementation Guidelines` section |
| `commands[]`, `readmodels[]` with `fields[]` | The exact fields. Never add one |
| `screens[]` | The screen: `id`, `title` (the page's name), `tags` (`browserClient`?), linked comments |
| `specifications[]`, `storylines[]` | What the user must see: success, each failure, the empty state. The rules themselves are in the grain |
| `businessRules` | Background. Where a scenario says something else, the scenario wins; mention it |
| `codeGen.uiPrompts` | Instructions the user typed for this UI. Apply each one; they win over the mockup |
| `interactionModel` | What happens around the screen: `use-ui-interaction-model` |
| `comments[]` of the elements | Hints. Resolve the ones you used, with the call in `learn-eventmodelers-api` |
| `notes[]` | The UI contract, see part 2 |
| `lastAttempt` | An earlier build failed. Don't repeat what failed |

Also read `chapters.json` next to `index.json`, if it exists: the entry whose `id` is the slice's `chapterId`, and in it the lane of the slice's
elements. Their descriptions count like the slice's own; where they differ, the slice wins.

## 2. The UI contract

The `ui-contract` skill, "How the UI build kit looks the contract up", says where it is. It names:

- **The grain**: interface, method, key, the command or parameters, the response, and every error. Server pages use this part.
- **The endpoint**, only when one exists: an OpenAPI operation. Browser pages use this part.

Check it against the code: open the interface in `../../src/Features/<Domain>/Abstractions`. The code wins over the contract, and the contract over
`fields[]`. Note a difference in one line as a code comment.

- **No contract**: run `/load-slice` once. If there is still none, find the interface in `Abstractions` yourself. If the grain method exists, build against
  it and say so in your reply.
- **No grain method**: stop with `/request-feedback`: the backend slice isn't built yet.
- **Screen tagged `browserClient` and no endpoint**: stop with `/request-feedback`. The backend kit builds one when the slice is set back to `Planned`.

## 3. The screen

Skip this when `ui-baseline check` says `UNCHANGED`, or `CHANGED` without `SCREEN_CHANGED`.

1. `mcp__eventmodelers__get_node` with the screen's `id`. The mockup is in `meta.pages` (HTML, one per page) and its marked regions in `meta.marks`.
2. **Find this slice's region**: the element whose `data-em-mark-id` belongs to this slice. A mark with `component: true` is the slice's region, unless the
   interaction model has a `component-placed` event that names another. Without marks, the whole page belongs to the slice.
3. **Read the bubbles**: `data.screenBubbles.items[]` are the author's notes on spots of the mockup. Those in the slice's region are requirements.
   Say in your reply what you did with each.
4. **Find the actor**: `mcp__eventmodelers__get_board_outline` for the screen's chapter gives each node's `lane`. Written in PascalCase, it is the folder.
5. **Find the data**: `mcp__eventmodelers__get_connected_nodes` for the screen lists every read model linked to it, also those of other slices.
6. Read the `learn-styleguide` skill. Where it differs from the mockup's styling, the style guide wins.

If the slice has no screen in `slice.json`, build the component without a page and say so.

**Where does each text come from?** Go through the region and decide for every text whether it is a label (headings, captions, help: keep it) or a value
(names, rows, numbers, dates, options, the selected entry: take it from a read model or a type of the domain). A value without a source isn't
shown. Say so in your reply instead of writing the sample into the page.

## 4. The page

Search both projects for the page: `<Screen>Page.razor`, or the same title in `<PageTitle>`.

- **It doesn't exist**: create it with the whole structure of the screen. Regions of slices that aren't built yet keep their labels and get a comment
  with the slice's name. No sample values.
- **It exists**: change only this slice's region, usually one line with its component. Leave the rest alone.
- The address comes from the title in lower case with hyphens, or fits the pages that are there, such as `/tickets/new`.
- Add the menu link, if people open the page directly.
