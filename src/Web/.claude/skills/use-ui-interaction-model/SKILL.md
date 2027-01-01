---
name: use-ui-interaction-model
description: Build what happens around a screen in the Blazor web app - dialogs, navigation, selection, filters, visibility and refreshes - from the interactionModel in slice.json. Called by build-ui-state-change and build-ui-state-view, never on its own.
---

# Use the interaction model

Run this only when `slice.json` has an `interactionModel`. It describes what happens around the screen, as steps: the user does something (`command`), and the
UI reacts (`events`).

```json
"interactionModel": {
  "steps": [
	{ "command": { "title": "Open order", "kind": "navigate" },
	  "events":  [{ "title": "Navigated", "kind": "navigated", "field": "orderId",
					"screens": [{ "id": "s-2", "title": "Order" }] }] }
  ]
}
```

- Steps with `phase: "pre"` happen when the page opens, before the user does anything. All others follow after the slice's own step, in order.
- **The event carries the links**: `screens` (with `page`, counted from 0), `readModels`, `marks`, `field` and `fields`. The command never does.
- It is about the UI only. Never make a rule, a check or a calculation of the domain out of a step.
- `description` is what the person wrote about the item. Read it.

## First: is every item clear?

Go through **all** items before you build one. An item is clear when the table's "Needs" column is met by the slice, the board or the code. If any item isn't,
build none of the unclear ones and call `/request-feedback` **once**, with the full list: the item, the step, what is missing, and the smallest thing to
model. Don't guess here: a guessed permission or condition hides a gap in the model. This is the one place where "assume and build" doesn't
apply. Items without a `kind` are the exception: take the most sensible reading and say so in a comment.

`/request-feedback` marks the slice `Blocked`. Keep the component you built, and don't record another status.

## Each kind

| Kind | Needs | Build |
|---|---|---|
| `open-modal` → `modal-opened` | The screen it shows | A `<Name>Dialog.razor` with `MudDialog`, opened with `IDialogService`. Its content comes from that screen's mockup, its data from that screen's read model. Cancel and close are part of a dialog |
| `submit` → `submitted` | A command in the slice | The component of `build-ui-state-change`. `submitted` is its success |
| `click-component` → `component-clicked` | A mark that exists in the screen | `OnClick` of that element. What happens is in the next event |
| `navigate` → `navigated` | The target screen | See [Navigation](#navigation) |
| `select-item` → `selection-changed` | The list's read model | `OnRowClick` of the table and an `EventCallback` with the row's `field`. The page keeps the selection and passes it on as a parameter |
| `filter` | The list's read model, and a parameter for it on the grain or endpoint | A field that reloads the table: `MudTable.ReloadServerData()`. Without such a parameter it is unclear: the view needs it in the backend |
| `component-updated` | The read model | Load again: `ReloadUntilAsync` after a command, a changed parameter after a selection |
| `component-rendered` | The screen | A component from that screen's mockup, at this place. Reuse one that exists |
| `component-placed` (pre) | A mark or description that names one existing component | Put that component there. Without marks, use the screen's `component` mark, if there is exactly one. Never build a second layout or menu |
| `check-visibility` → `visibility-checked` | The data that the `condition` needs, in a read model | Read the condition as a sentence and write it as an `@if` over those fields. Test both outcomes |
| `check-permission` → `permission-checked` / `permission-denied` | Sign-in with roles in the app, `roles`, and a screen for "denied" | `AuthorizeView` or `[Authorize(Roles = "...")]` on the page. This only hides things: the grain has to check as well. **The starter has no sign-in, so there this item is always unclear** |
| `item-highlighted` | `field`, and sign-in | A class on the row whose `field` is the user's ID |
| No `kind` | | What title, description and `fields` say |

Two slices on one page talk to each other through the page: an `EventCallback` up, a parameter down. A component of this slice never uses one of another
slice. If a dialog shows a read model of another slice, the page opens that slice's component in it.

## Navigation

1. Find the target page by the event's screen title: `<Screen>Page.razor`, or the same `<PageTitle>`. Take the address from its `@page` line, or use its `Url(...)`
   method. Never make up an address from the title.
2. Pass on `field` and `fields`: a value that says which record it is goes in as a route parameter, any other as a query parameter
   (`[SupplyParameterFromQuery]`). The values come from the form or the row, never from the mockup.
3. Use `Href` for a link and `NavigationManager.NavigateTo` after an action.
4. If this click follows a command, tell the target page to wait for the read model, like `TicketPage.Url(ticketId, justOpened: true)`.
5. From a browser page to a server page, and the other way around, the same calls work. The browser page then loads anew, so nothing that is only in memory
   comes along.
6. The target page doesn't exist yet: create it with the screen's title and structure as `reading-the-slice.md`, part 4, says, without the other slice's
   data. The link then works, and the other slice fills in its region later.

## Check

- Every step is built, or is in the one `/request-feedback`.
- Each event has a visible result. Say in your reply where the user sees it.
- Tests cover a step that shows or hides something, or that changes what another component loads.
