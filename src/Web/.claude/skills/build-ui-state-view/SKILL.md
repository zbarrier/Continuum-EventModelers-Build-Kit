---
name: build-ui-state-view
description: Build the UI of a STATE_VIEW slice in the Blazor web app - a MudBlazor section or table that reads the slice's read model from its query grain, or from the API for a screen tagged browserClient. UI kit in src/Web only; the read model itself is built by build-state-view.
---

# Build the UI of a state view

One component that reads the slice's read model and shows it.

Read first, every time:

- `../build-ui-state-change/references/reading-the-slice.md`: what to take from `slice.json`, the UI contract and the screen
- `../build-ui-state-change/references/blazor-conventions.md`: where code goes and how it looks

Worked example: `Helpdesk.Web/Components/Support/OpenTicketsSection.razor` (a list) and `TicketDetailsSection.razor` (one record) on the server,
`Helpdesk.Web.Client/Customer/ReportedProblemSection.razor` in the browser.

## Step 1 — Read

Follow `reading-the-slice.md`, parts 1 to 3. After it you know:

- the read model's fields and which of them the screen shows
- the grain's interface, method, key and errors, or the endpoint for a `browserClient` screen
- every read model linked to the screen. One of another slice has its own section; use its fields, not the mockup's values
- the actor folder, the page's title, the slice's region in it, and which project it belongs to

**One record or a list?** The grain decides: a per-key grain gives one record, a list grain a page of records. If the screen shows one record and only a
list exists, don't search through the list: report it as a gap of the model.

**Which record?** Its key comes from the page's address, from the page that links to it, or from a selection (`use-ui-interaction-model`). Never from the
mockup.

## Step 2 — Build the component

| | Server | Browser |
|---|---|---|
| A list | Copy `OpenTicketsSection.razor`: `MudTable` with `ServerData`, `skip` and `take` to the grain | The same table, with a `GET` in `LoadAsync` |
| One record | Copy `TicketDetailsSection.razor` | Copy `ReportedProblemSection.razor` |

- The key is an `[EditorRequired]` parameter. The component loads its own data; the page doesn't pass it in.
- Load again when the key changes, and ignore an answer for the previous key, as `TicketDetailsSection` does.
- Show these states: loading, the data, nothing there, and could not be loaded. `NotFound` of one record is "nothing there", not an error.
- A field without a value gets a text that makes sense, such as "Nobody yet". Don't leave an empty space.
- A value the mockup shows that can be seen directly from a field is fine, such as "Closed" when `ClosedAt` has a value. Anything that needs a rule or a
  calculation belongs in the read model; report it.
- If another component of the page needs to know what was loaded, add an `EventCallback`, like `Loaded`.
- If a command changes this data, add `ReloadUntilAsync`, so the page can wait for the change.

## Step 3 — Interaction model

When `slice.json` has an `interactionModel`, invoke `use-ui-interaction-model`. Otherwise go on.

## Step 4 — Put it on the page

Follow `reading-the-slice.md`, part 4.

If the page belongs to a command that was built first, check what happens after that command: the page can now go to this view or reload it. Change that on
the page only, not in the other slice's component.

## Step 5 — Tests

`../../tests/Web/<Actor>/<Component>Tests.cs`, like `OpenTicketsSectionTests.cs`, `TicketPageTests.cs` or `ReportProblemTests.cs`. Conventions, section 9,
lists what to test. Use clearly different values in every field, so that a mix-up is found.

## Step 6 — Check

- Every shown value comes from a field, and every field the screen shows is there.
- No sample value of the mockup is in the code.
- Nothing is filtered or sorted in the component.
- A `browserClient` component doesn't use `IClusterClient`, and a server component doesn't use `HttpClient`.

```bash
dotnet build ../../Helpdesk.slnx --nologo -v q
dotnet test --project ../../tests/Web/Helpdesk.Web.Tests.csproj --no-build --filter-class '*.<Component>Tests'
```

Then `npx @eventmodelers/cli ui-baseline record`, and go on with the next step of `.build-kit/CLAUDE.md`.

## Report

Say: which page and component, server or browser, where the key comes from, what you did with each UI prompt and bubble, every assumption, and what is
missing in the model.
