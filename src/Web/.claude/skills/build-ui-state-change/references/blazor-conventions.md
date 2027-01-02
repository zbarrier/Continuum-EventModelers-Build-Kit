# Blazor conventions

Paths are relative to `src/Web`. The Tickets pages are the worked example; copy from them.

## 1. Where things go

| What | Server project | Browser project (`browserClient`) |
|---|---|---|
| Page | `Helpdesk.Web/Components/<Actor>/<Screen>Page.razor` | `Helpdesk.Web.Client/<Actor>/<Screen>Page.razor` |
| Form or button of a command | `Helpdesk.Web/Components/<Actor>/<Command>Form.razor` or `<Command>Button.razor` | `Helpdesk.Web.Client/<Actor>/…` |
| Read model | `Helpdesk.Web/Components/<Actor>/<ReadModel>Section.razor` | `Helpdesk.Web.Client/<Actor>/…` |
| Dialog | `Helpdesk.Web/Components/<Actor>/<Name>Dialog.razor` | `Helpdesk.Web.Client/<Actor>/…` |
| Tests | `../../tests/Web/<Actor>/<Component>Tests.cs` | the same |

- Every component has one of these suffixes. Without one, `OpenTicket.razor` would clash with the domain's `OpenTicket` type. For the same reason, don't
  name a folder after a type or a domain namespace.
- The first line of each file is a comment that names its screen, command or read model: `@* Opens a ticket (OpenTicket). *@`.
- Put code in the `@code` block. Move it to a class of its own only when two components need it.
- Styles come from MudBlazor parameters, its utility classes (`pa-4`, `mb-4`) and the theme. Don't add CSS files.

## 2. Server pages

- A page needs only `@page`. `App.razor` runs it on the server without prerendering, so `OnInitializedAsync` runs once.
- Inject `IClusterClient` and call the grain the UI contract names: `ClusterClient.GetGrain<ITicketGrain>(ticketId)`. Don't wrap it in a service.
- A new domain needs a reference to its `Abstractions` project in `Helpdesk.Web.csproj` and its namespaces in `Components/_Imports.razor`. Never reference
  a `Grains` or `Projections` project.
- A read can fail with an exception too, for example when the silo is down. Catch it, log it, and show a short text without details.
- Show times with `DisplayFormat.Time`. The server doesn't know the user's time zone.
- Release what a component starts: implement `IDisposable` and cancel its token, like `TicketDetailsSection`.

## 3. Browser pages

Copy the top of `ReportProblemPage.razor`. Every browser page needs all of it:

```razor
@page "/report-problem"
@layout BrowserLayout
@attribute [ExcludeFromInteractiveRouting]
@attribute [BrowserPage]

<BrowserProviders />
```

- Without `[ExcludeFromInteractiveRouting]`, a link from a server page would keep the page on the server.
- Inject `HttpClient` and call the API with a path without a leading slash: `Api.GetAsync($"tickets/{id}")`. The web server forwards `/api` to
  `Helpdesk.API`, so the browser needs no other address and no CORS.
- The project can't use the domain's types. Write private records in the component with the property names of the UI contract.
- **Everything in this project is sent to the user.** No secrets, and no rule that matters may exist only here.
- `BrowserLayout` is plain HTML. Anything that reacts to a click belongs in the page.
- The page is empty until the browser has started it. `BrowserLayout` and its style sheet show "Loading..." until then, so a page doesn't need its own text for this.

## 4. Commands

- Server: `CommandForm`, as in `OpenTicketForm.razor`. Browser: `ApiForm`, as in `ReportProblemForm.razor`. Both block the button while sending, put a
  validation error on its field and show any other error above the form.
- Give every field its label in the dictionary, by the command's property name. An error of a field that isn't there is shown above the form.
- **Don't validate in the UI.** Send the command and show what comes back. No `Required`, no patterns, no disabled button for an empty field, unless
  the screen's bubbles or a UI prompt ask for it, and then only as a help for the user.
- A command that creates something on the server needs a new ID: create it once per form, not per click, so that trying again can't create a second one.
  In the browser, the API creates it, unless the contract asks for it.
- A command without fields to fill in is a button, like `CloseTicketButton.razor`.
- After success, call an `EventCallback`. The page decides what happens next.

## 5. Read models are a moment late

A read model follows its events with a short delay. After a command, the page that shows its result has to wait for it:

- Server: `ReadModelWait.UntilAsync(read, isUpToDate, token)`, see `TicketDetailsSection.ReloadUntilAsync` and the `opened` query parameter of `TicketPage`.
- Browser: read again after a short pause, as in `ReportedProblemSection`.
- The check looks at the data ("it has a closing time"), not at the clock. When time runs out, show what there is.

## 6. Lists

- Use `MudTable` with `ServerData`, as in `OpenTicketsSection`. The query grain does the paging; pass it `skip` and `take` and don't exceed its maximum.
- Sort and filter only through parameters of the grain or endpoint. Don't filter the rows of one page: the result would be wrong.
- "Nothing there" and "could not be loaded" are two different texts.

## 7. Pages and links

- A page that others link to has a static `Url(...)` method, like `TicketPage.Url`. Use it instead of writing the address again. A browser page can't use
  the method of a server page, so there write the address, such as `tickets`.
- Addresses have no leading slash (`tickets/new`), so the app also works below a sub path.
- An ID in an address is a route parameter with its type: `@page "/tickets/{Id:guid}"`. Name it `Id`: a parameter called `TicketId` would hide the
  `TicketId` type in that component.
- Add a menu link in `MainLayout.razor` for a page that people open directly. Leave out pages with a required route parameter.

## 8. From mockup to MudBlazor

Keep the structure, order, texts and fields of the mockup. Its exact look, CSS classes and inline styles aren't kept.

| In the mockup | MudBlazor |
|---|---|
| Card, panel, box | `MudPaper Class="pa-4" Elevation="1"` |
| Heading | `MudText Typo="Typo.h4" HtmlTag="h1"`, and `h6`/`h2` inside a section |
| Row, columns | `MudStack Row="true"`, `MudGrid` with `MudItem` |
| Text, email or password field | `MudTextField` with `InputType`, `Variant.Outlined` |
| Text area | `MudTextField Lines="4"` |
| Number, date, time | `MudNumericField`, `MudDatePicker`, `MudTimePicker` |
| Dropdown | `MudSelect`; for a long list `MudAutocomplete` |
| Checkbox, switch, radio buttons | `MudCheckBox`, `MudSwitch`, `MudRadioGroup` |
| Main button, other button | `MudButton` with `Variant.Filled` and `Color.Primary`, or `Variant.Outlined` / `Variant.Text` |
| Icon button | `MudIconButton` with an `aria-label` |
| Table or repeated rows | `MudTable` |
| Label and value pairs | `MudSimpleTable` with `<th scope="row">` |
| Cards in a row | `MudGrid` with one `MudItem` per record |
| Badge, tag, status | `MudChip` |
| Tabs, steps | `MudTabs`, `MudStepper` |
| Window over the page | `MudDialog`, opened with `IDialogService` |
| Message on the page, short confirmation | `MudAlert`, `ISnackbar` |
| Loading | `MudProgressLinear` with an `aria-label` |

Form fields keep their label. Don't use a placeholder instead of one.

## 9. Tests

One test class per form, button, section or page with behaviour of its own, in `../../tests/Web/<Actor>/`. Derive it from `WebTest`:

- `Grain<T>(key)` gives the fake grain for a key; `AnyGrain<T>(out keys)` one for any key, for an ID the form creates.
- `Api.Answer(...)`, `Api.AnswerProblem(...)` and `Api.Requests` are for browser components.
- `AssertShows(component, text)` waits for a text; `FieldError(component, label)` reads a text field's error.
- Make a real validation error with the domain's own type: `TicketTitle.Create("", nameof(OpenTicketCommand.Title)).Error`.
- Services are registered in the constructor of `WebTest`, because bUnit allows none after the first render.
- Read a MudBlazor parameter with `GetState(x => x.Error)`; reading the property gives warning MUD0012.

Test at least:

| Component | Tests |
|---|---|
| Form or button | The command is sent with the entered values and success is reported; a validation error is on its field; another error is above the form |
| Section | The data is shown; nothing there; the read fails |
| Page | Only when it connects components: one reloads after the other, or an action is hidden |

Scenarios of the slice describe rules that the grain's tests already check. Here, test what the user sees for each outcome. These tests don't run in a
browser: for a browser page they don't prove that WebAssembly starts or that the layout is right.

## 10. Sign-in

The starter has no sign-in, so every page is open to anyone who can reach it. The settings are in `../../.build-kit/CLAUDE.md`. Don't add users, roles or
`[Authorize]` in a UI slice. Sign-in is a task of its own:
`../../.claude/skills/build-state-change/references/tenancy-and-sign-in.md`.
