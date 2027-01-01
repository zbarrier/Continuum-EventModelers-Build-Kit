---
name: build-ui-state-change
description: Build the UI of a STATE_CHANGE slice in the Blazor web app - a MudBlazor form or button that sends the slice's command to its grain, or to the API for a screen tagged browserClient, and shows each result. UI kit in src/Web only; the grain itself is built by build-state-change.
---

# Build the UI of a state change

One component that sends the slice's command and shows what comes back. The grain decides whether the command is allowed.

Read first, every time:

- `references/reading-the-slice.md`: what to take from `slice.json`, the UI contract and the screen
- `references/blazor-conventions.md`: where code goes and how it looks

Worked example: `Helpdesk.Web/Components/Support/OpenTicketForm.razor` and `CloseTicketButton.razor` on the server,
`Helpdesk.Web.Client/Customer/ReportProblemForm.razor` in the browser.

## Step 1 — Read

Follow `reading-the-slice.md`, parts 1 to 3. After it you know:

- the command's fields, and for each one: does the user fill it in, does the page know it (the ID in the address, another component), or is it new (the ID of
  something created)?
- the grain's interface, method, key and errors, or the endpoint for a `browserClient` screen
- the actor folder, the page's title, the slice's region in it, and which project it belongs to

A field that nobody fills in and that no page knows is a gap. Build the rest, leave the field out of the form if the command allows it, and report it.
Never show an ID as a field for the user to fill in, unless the mockup does.

Tenant and user are never fields of a form. The grain takes them from the signed-in user.

## Step 2 — Build the component

Server, copy `OpenTicketForm.razor`:

- inject `IClusterClient`, `ISnackbar` and a logger; create a `CommandForm` with the label of each field
- one MudBlazor field per command field the user fills in, in the order of the mockup, with its `Error` and `ErrorText`
- `_form.SubmitAsync(() => grain.XAsync(new XCommand(...)))`; `null` means it failed and the form shows why
- options of a dropdown come from the domain's type (`TicketPriority`) or from a read model

Browser, copy `ReportProblemForm.razor`: the same with `ApiForm`, `HttpClient` and private records for the request and the response.

A command without fields to fill in is a button, like `CloseTicketButton.razor`.

Go through every error in the contract and decide where the user sees it. `CommandForm` and `ApiForm` already show all of them; a UI prompt or a scenario
may ask for more, such as a link to the thing that already exists.

## Step 3 — Interaction model

When `slice.json` has an `interactionModel`, invoke `use-ui-interaction-model`. Otherwise go on.

## Step 4 — Put it on the page

Follow `reading-the-slice.md`, part 4. The page handles the component's `EventCallback`:

- it goes to another page: `NavigationManager.NavigateTo(TicketPage.Url(ticketId, justOpened: true))`, as `OpenTicketPage` does
- or another section of the page shows the result: `ReloadUntilAsync`, as `TicketPage` does

Both wait for the read model (conventions, section 5). If the interaction model and the scenarios don't say what happens after success, stay on the
page, show a short confirmation and empty the form. A form that creates something needs a new ID then.

## Step 5 — Tests

`../../tests/Web/<Actor>/<Component>Tests.cs`, like `OpenTicketFormTests.cs` or `ReportProblemTests.cs`. Conventions, section 9, lists what to test.

## Step 6 — Check

- Every command field is filled in by the user, known to the page, or created, and no other field exists.
- No rule of the domain is in the component.
- No sample value of the mockup is in the code.
- A `browserClient` component doesn't use `IClusterClient`, and a server component doesn't use `HttpClient`.

```bash
dotnet build ../../Helpdesk.slnx --nologo -v q
dotnet test --project ../../tests/Web/Helpdesk.Web.Tests.csproj --no-build --filter-class '*.<Component>Tests'
```

Then `npx @eventmodelers/cli ui-baseline record`, and go on with the next step of `.build-kit/CLAUDE.md`.

## Report

Say: which page and component, server or browser, what happens after success, what you did with each UI prompt and bubble, every assumption, and what is
missing in the model.
