# UI Build Kit

This kit builds the screens of a board as a **Blazor Web App** with **MudBlazor**. It runs in `src/Web`. The backend kit in the
repository root builds the grains first and then hands each slice over with status `Waiting`; this kit picks it up from there.

All paths below are relative to `src/Web`, which is also the folder you start in.

Build only what people see. Rules, validation and calculations are in the grains. A slice with `processors` has no screen and
isn't for this kit.

## Skills

Claude Code loads the skills of this folder and of the repository root. Use these:

| Skill | For |
|---|---|
| `build-ui-state-change` | A slice with a command |
| `build-ui-state-view` | A slice with a read model |
| `use-ui-interaction-model` | A slice whose `slice.json` has an `interactionModel`. The two build skills call it |
| `apply-ui-layout` | A slice with a screen and nothing else: the look of the app around the pages |
| `init-style-guide`, `learn-styleguide` | Saving and reading the style guide |
| `connect`, `load-slice`, `request-feedback`, `update-slice-status`, `ui-contract`, `learn-eventmodelers-api` | Shared with the backend kit, in `../../.claude/skills` |

**Never use `build-state-change`, `build-state-view` or `build-automation` here.** They build the backend. If your agent doesn't load skills
from parent folders, read `../../.claude/skills/<name>/SKILL.md` yourself.

The code conventions are in `.claude/skills/build-ui-state-change/references/blazor-conventions.md`. Read them before you write code.

## The projects

| Project | What it is |
|---|---|
| `Helpdesk.Web` | The server project. Its pages run on the server and call the grains directly. **Every screen goes here, unless it is tagged `browserClient`** |
| `Helpdesk.Web.Client` | The browser project (WebAssembly). Only for screens tagged `browserClient`. Its pages call `Helpdesk.API` over HTTP. It may stay empty |
| `../../tests/Web` | The component tests of both projects. One test project is enough: the tests run in .NET, never in a browser |

The Tickets pages are the worked example. They build and their tests pass. Copy their shape, and don't change them while you build another
slice.

## Which project a screen belongs to

Look in `slice.json` at the `tags` of the slice's screen. An entry is a text or an object with a name; ignore upper and lower case.

- **No `browserClient` tag**: the server project.
- **`browserClient`**: the browser project, as a page of its own. It needs an endpoint in `Helpdesk.API`, which the backend kit builds for tagged
  screens. Without an endpoint in the slice's UI contract, stop and use `/request-feedback`: the backend slice has to be built again.
- No `tags` in `slice.json`, but a UI prompt (`codeGen.uiPrompts`) says `browserClient`: treat the screen as tagged.
- Slices that share a screen title share one page, so their screens need the same tag. If they differ, use `/request-feedback`.
- Mention any other tag in your reply. It changes nothing.

## Path limits

Stay inside:

- `Helpdesk.Web/Components/<Actor>/` and `Helpdesk.Web.Client/<Actor>/`: the pages and components of the slice
- `../../tests/Web/<Actor>/`: their tests, and `../../tests/Web/WebTest.cs` when a test needs another service
- `Helpdesk.Web/Components/Layout/MainLayout.razor`: one menu link for a new page. Anything else of the layout is changed only by `apply-ui-layout`
- `Helpdesk.Web/Helpdesk.Web.csproj` and `Helpdesk.Web/Components/_Imports.razor`: a reference to a new domain's `Abstractions` project

Never change `src/Features`, the silo, the worker or the API from here. If something is missing there, that is a question for the backend kit.

## Guidelines

1. **A screen's title is the name of its page.** Slices whose screens have the same title share one page. Each slice builds its own component,
   and the page puts them together.
2. **A page's folder is its actor**: the lane of the screen on the board, such as `Support` or `Customer`.
3. Only pages use components of several slices. A component never uses another slice's component.
4. **The mockup shows structure, text and fields, not the code.** Build it with MudBlazor components. Don't load Bulma, Bootstrap or Tailwind and
   don't copy inline styles. The look comes from `HelpdeskTheme` and the style guide.
5. **The values in a mockup are samples.** Names, rows, counts, dates and options come from the read model or the domain's types, never from the
   mockup.
6. All fields come from `slice.json`. Don't invent any.
7. Every result is visible: loading, empty, not found, each error, and success.

At the start of every session, read `.build-kit/AGENTS.md` if it exists. It is generated from the learnings recorded so far. Record a new one with
`npx @eventmodelers/cli learn "<one terse line>" --topic <topic>`, never by editing the file.

When working from a queued task, claim the slice first as `lib/prompt.md` says. When the task request names the slice to build (a run-loop build), the
run loop has already set it to `InProgress` and pushes the final status itself: don't call `update-slice-status`, and record the outcome with
`npx @eventmodelers/cli slice-status <status>`.

## Building a slice

**Always use the skills. Never build a slice by hand.**

**Default: make a reasonable assumption and build the slice.** If a detail is unclear, take the most sensible reading, build it, and record the
assumption in one line as a code comment. Use `/request-feedback` only when the slice can't be built at all, in these cases, or when a skill says so:

- The grain interface or the method that the slice needs doesn't exist. C# can't compile against it, so there is no page with sample data to build in
  the meantime.
- A `browserClient` screen has no endpoint.
- An item of the interaction model isn't clear (see `use-ui-interaction-model`).

Steps:

1. Read `.build-kit/.slices/<context>/<slice>/slice.json`. If it is missing, or has only id, title, status, sliceType and contextName, it is a summary,
   not an empty slice: run `/load-slice` with its `sliceId` and read it again.
2. Choose the skill. Take the first that fits:
   - `processors` isn't empty, or `sliceType` is `AUTOMATION` or `TRANSLATION` → not for this kit, use `/request-feedback`
   - `screens` isn't empty, and `commands` and `readmodels` are → `/apply-ui-layout`
   - `commands` isn't empty → `/build-ui-state-change`
   - `readmodels` isn't empty → `/build-ui-state-view`
   - No screen at all → there is nothing to build. Say so with `npx @eventmodelers/cli info "..." --kind note` and finish as `Done`
3. **Baseline gate.** Run `npx @eventmodelers/cli ui-baseline check` before you change code, and act only on its verdict. `lib/prompt.md` explains each
   one. Run `ui-baseline record` after the checks pass and before you commit.
4. Follow the skill completely.
5. **Verify against `slice.json`**: every field of the command or read model that the screen shows is in the code, and no other. Search the
   components for the mockup's sample texts; a name, row or number found there is a bug.
6. Run the quality gate:

   ```bash
   dotnet build ../../Helpdesk.slnx --nologo -v q
   dotnet test --project ../../tests/Web/Helpdesk.Web.Tests.csproj --no-build --filter-class '*.<Component>Tests'
   ```

   The build must have no warnings, and at least one test must run. The tests don't need Docker.
7. Commit with `feat: [Slice Name]` and set the status to `Done`.

## Example

The state change `Open Ticket`, the list view `Open Tickets`, and a page for the browser:

```text
Helpdesk.Web/Components/Support/
  OpenTicketPage.razor          the screen Open Ticket
  OpenTicketForm.razor          the command OpenTicket
  TicketQueuePage.razor         the screen Ticket Queue
  OpenTicketsSection.razor      the read model OpenTickets
  TicketPage.razor              the screen Ticket, shared by two slices
  TicketDetailsSection.razor    the read model TicketDetails
  CloseTicketButton.razor       the command CloseTicket
Helpdesk.Web.Client/Customer/
  ReportProblemPage.razor       the screen Report a Problem, tagged browserClient
  ReportProblemForm.razor       POST /tickets
  ReportedProblemSection.razor  GET /tickets/{ticketId}
../../tests/Web/
  Support/OpenTicketFormTests.cs, OpenTicketsSectionTests.cs, TicketPageTests.cs
  Customer/ReportProblemTests.cs
```
