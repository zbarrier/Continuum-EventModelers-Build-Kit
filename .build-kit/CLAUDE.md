# Project Configuration

This project builds a .NET backend with the **Continuum** framework: Orleans grains whose events are stored in KurrentDB, and read
models in Orleans grain storage, Postgres or RavenDB. Domain events are in
`src/Features/<Domain>/Abstractions/<X>Aggregate/Slices/`; read them to understand the global structure.

## Settings

Change these to fit your app. The build skills read them.

```text
Tenancy:           off        (off | on)
Identity:          off        (off | on)
Read-model store:  Postgres   (Postgres | RavenDB)
HTTP endpoints:    browserClient  (off | browserClient | on)
State machine:     only when the model shows a lifecycle status
```

- **Read-model store** decides where generated list views are stored. Keep `ReadModels:Store` in
  `src/Helpdesk.AppHost/appsettings.json` the same, because that decides which database the app runs with. List views exist only in the store
  they were built for, so choose before you build the first one.
- **HTTP endpoints** decides which slices get an endpoint in `src/Helpdesk.API`. The pages in `src/Web/Helpdesk.Web` run on the server and call the
  grains themselves, so they need none.
  - `browserClient`: only slices whose screen has the tag `browserClient` on the board, because that page runs in the browser.
  - `on`: every state change and state view. Choose it when other apps call the API, such as a mobile app.
  - `off`: none. Screens tagged `browserClient` then can't be built.

  The setting decides with handover on, too. Translations started by another system get an endpoint with every setting.
- **Tenancy** and **Identity** (sign-in) aren't in the starter. Before the first real event is stored, add them as a task of their own by following
  `.claude/skills/build-state-change/references/tenancy-and-sign-in.md`, and only then set them to `on`. Tenancy needs Identity.

## Domains and aggregates

Boards usually don't say which aggregate a command belongs to, so this table does. Fill it in before you build. The agent adds a row when
one is missing, and changing an aggregate later means moving events.

| Board context | Domain | Aggregate | Commands |
|---|---|---|---|
| (the starter's example) | Tickets | Ticket | Open Ticket, Assign Ticket, Close Ticket |

## File Structure Constraints

- **Strict Path Limitation**: stay inside `src/Features/<Domain>/` and `tests/Features/<Domain>/` of the slice's domain, plus the places where a slice registers itself: `Program.cs` and `appsettings.json` of `src/Helpdesk.Silo` and `src/Helpdesk.Subscriptions.Worker`, `src/Helpdesk.Subscriptions.Worker/<Domain>/`, and `src/Helpdesk.API` when the slice needs an endpoint. `src/Web` and `tests/Web` belong to the UI build kit; change them only when the build breaks because a grain changed. A slice that needs a new project (a new domain, or a domain's first list view or automation) also changes `Helpdesk.slnx` and the project references.
- **Slice Organization**: a domain is a feature folder, and inside it each slice has its own file per layer. Commands of one aggregate share one grain, split over partial classes.

## Code Standards

- **Language**: C# 14 on .NET 10
- **Module System**: one project per layer of a domain; package versions are in `Directory.Packages.props`
- **Type Safety**: nullable reference types are on, and the build must have no warnings
- **Conventions**: `.claude/skills/build-state-change/references/continuum-conventions.md`

## Development Guidelines

1. Each slice should be self-contained and focused on a specific domain
2. Maintain clear separation of concerns within each slice
3. Rules live in the grain that handles the command. Endpoints, automations and projections hold none
4. Commands and queries return `Result<T>`; expected failures are errors, not exceptions
5. Never rename a stored event or change its type name, and never take the user from a command or a request
6. Copy the shape of the Tickets domain. It is the worked example, so don't change it while building another slice
7. Slice names are case-insensitive

At the start of every session, read `.build-kit/AGENTS.md` if it exists to load accumulated project learnings. It is generated from the learnings recorded so far — record a new one with `npx @eventmodelers/cli learn "<one terse line>" --topic <topic>`, never by editing the file.

When working from a queued task, invoke the `update-slice-status` skill with `InProgress` status before doing anything else. When the task request names the slice to build (a run-loop build), the run loop has already set it to `InProgress` and pushes the final status itself — do not call `update-slice-status`; record the outcome with `npx @eventmodelers/cli slice-status <status>`.

## Building a Slice

**CRITICAL: You MUST always use the provided skills to build slices. NEVER implement a slice manually.**
**ALL fields, event names, command names, and business rules MUST come exclusively from slice.json. Do NOT invent, assume, or guess any field or logic not present in the slice definition.**

**Default: make a reasonable assumption and build the slice.** If a detail is unclear or missing (an example value, a field type, a status mapping, a referenced event that isn't modeled yet, ...), pick the most sensible interpretation from `slice.json`, its specifications and the surrounding model, build it, and record each assumption in one line as a code comment. Ambiguity alone is never a reason to stop. **Only if the slice literally cannot be built** — nothing runnable can be produced even with sensible assumptions — invoke `/request-feedback` with the specific question; it posts the question as a comment on the slice and marks it `Blocked`. That must be the absolute exception; a `Blocked` slice should mean "impossible without a human", never "the agent preferred to ask".

When asked to build a slice, always follow this flow:

1. Read the slice definition from `.build-kit/.slices/<context>/<slicename>/slice.json`.
   **If `slice.json` is missing, or has no `commands`, `events`, `readmodels`, `screens` or `processors` (only id/title/status/sliceType/contextName), it is a summary stub, not an empty slice — never conclude "nothing to build" from it.** Run `/load-slice` with the slice's `sliceId` to pull the full definition from the board and re-read `slice.json`. Only a slice that is still empty after that full fetch is genuinely empty.
2. Determine the slice type. Take the first that fits:
   - **Screen only** — `screens` is non-empty and everything else is empty. It is a layout for the UI build kit, so there is nothing to build here. Finish with `Waiting` when handover is on, else with `Done`
   - **Translation** — `sliceType === "TRANSLATION"` → read `description` and `notes` from slice.json for hints; default to `/build-automation` if nothing else is specified
   - **Automation** — `processors` array is non-empty → invoke `/build-automation`
   - **State-view** — `sliceType === "STATE_VIEW"`, or `readmodels` is non-empty and `commands` is empty → invoke `/build-state-view`
   - **State-change** — `commands` is non-empty → invoke `/build-state-change`
   - **Events only** — only `events` is non-empty. The event is built by the slice of the command that records it (its `INBOUND` dependency), so this slice has nothing to build of its own. If the event exists in code with every field, run its tests and finish. If its command isn't built yet, or no command records it, say so with `npx @eventmodelers/cli info "..." --kind limitation` and use `/request-feedback`
3. Invoke the matching skill and follow its instructions completely. Do not deviate.
4. **Baseline gate**: before you change any code in step 3, run `npx @eventmodelers/cli build-baseline check --scope backend` and act only on its verdict — `UNCHANGED` means nothing on the board changed since the last recorded build: do not rebuild, just run the slice's tests and finish; `NO_BASELINE`/`UNKNOWN` mean one full field-by-field diff of slice.json against the code; `CHANGED` lists exactly which elements changed, were added or removed — diff and fix only those. After the checks pass and before committing, run `build-baseline record --scope backend`. A screen or UI prompt change never triggers a backend build, with one exception: if the slice needs an endpoint (conventions, section 8) and has none, build it, whatever the verdict. That happens when a screen gets the tag `browserClient` later. With handover on, publish the UI contract again when it is missing or no longer fits.
5. **Verify against slice.json**: After the skill completes, check that every command field, event field, and specification in slice.json appears in the implementation. No invented fields — if it is not in slice.json, it must not be in the code. This applies even when the slice was previously `Done` and reappears as `Planned` — never dismiss a mismatch as "already implemented" or harmless drift; diff slice.json against the code field by field and update the code to match every change.
6. Run quality checks: `dotnet build Helpdesk.slnx --nologo -v q`, then the slice's tests only, with the filters in the skill's **Quality gate**: `dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<Name>Tests'`, where the name is that of the command, view or processor. List view tests need Docker.
7. If checks pass, commit with `feat: [Slice Name]` and set slice status to `Done`. For STATE_VIEW/STATE_CHANGE slices when `handover` is enabled the status to set is `Waiting`, not `Done` — see the `ui-contract` skill, Step 4.

After you are done, automatically run the tests for the slice that was edited.

## Example Slice Structure

The state change `Assign Ticket`, the list view `Open Tickets` and the automation `Assign On-Call Agent`:

```text
src/Features/Tickets/
  Abstractions/TicketAggregate/Slices/AssignTicket.cs        command, response, event, grain method
  Abstractions/ValueObjects/TicketId.cs                      checks a value; one file per type
  Grains/TicketAggregate/Slices/AssignTicket.cs              rules and state change
  Abstractions/ReadModels/OpenTickets.cs                     what the view returns
  Projections/OpenTickets.cs                                 reader and projection interfaces
  Projections.Postgres/OpenTickets/                          row, projection, reader
  Projections.RavenDB/OpenTickets/                           the same for RavenDB; build only the store in the settings
  Grains/ReadModels/OpenTicketsGrain.cs                      query grain
  Automations/AssignOnCallAgent/TicketAssignerGrain.cs       reacts to Ticket Opened
src/Helpdesk.Subscriptions.Worker/Tickets/OpenTicketsProjectionSubscription.cs
src/Helpdesk.API/Tickets/TicketEndpoints.cs                  only when the slice needs an endpoint
tests/Features/Tickets/
  TicketAggregate/AssignTicketTests.cs
  ReadModels/OpenTicketsProjectionTests.cs, OpenTicketsGrainTests.cs
  Automations/TicketAssignerTests.cs
```

## UI Contract

`build-state-view` and `build-state-change` end by invoking the shared `ui-contract` skill when handover is on (publishes the
slice's contract for the UI build kit in `src/Web`; skipped with handover off). The contract describes the grain and, when the slice has an
endpoint, also its OpenAPI operation; see `.claude/skills/build-state-change/references/ui-contract-from-openapi.md`.
