---
name: build-state-view
description: Build a STATE_VIEW slice with Continuum - a read model kept up to date from KurrentDB events, either as one projection grain per key or as a list in Postgres or RavenDB, read through a query grain. Use for slices with readmodels and no commands.
---

# Build State View Slice

> Before doing anything else, read the slice definition from `.slices/{Context}/{slicename}/slice.json`.
> This file is the **source of truth** for all fields, events, and metadata — never invent
> fields not defined there. Keep this line verbatim; it applies to every stack.

The folder is `.build-kit/.slices/`. Also read `../build-state-change/references/continuum-conventions.md`: names, field types,
errors and host wiring.

---

## What a State View Slice is

A read model built from events, and a grain that returns it. There are two kinds:

| | Per-key view | List view |
|---|---|---|
| Answers | "Show me this one" | "Show me all that ...", search, sorting, paging |
| Built by | A projection grain per key, in the Silo | A projection in the Subscriptions Worker |
| Stored in | Orleans grain storage | A Postgres table or a RavenDB collection |
| Read through | The projection grain itself | A stateless query grain |
| Example | `TicketDetails` | `OpenTickets` |

A new view also covers everything that happened before it was built, provided it has a subscription of its own: a new stream provider for a
per-key view (Step 3a), a new subscription for a list view (Step 3b). Both are updated shortly after the command, not in the same
transaction.

## Step 1 — Read the slice.json

From the slice definition, extract:
- **sliceName** — the slice title
- **context** — the bounded context
- **readmodels[]** — the read model(s) this slice serves, with their fields
- **dependencies[]** of each read model — its `INBOUND` `EVENT` entries are the events that feed it. Their fields are in the slices
  that own them, and in the C# events once those are built
- **specifications[]** — test scenarios (given/when/then)

An event that feeds the view but isn't built yet: handle the events that exist, and list the missing ones in a comment and an
`info`. The slice that adds the event also updates the view. If **none** of them is built, use `/request-feedback`, because there is
nothing to build the view from.

> **Slice documentation**: the slice's own `description` (slice.json, top level — markdown with the general rules and information about the slice) states what the slice covers and which rules apply. Read it before building; its rules, defaults and constraints are requirements like the specifications (never override them, never invent beyond them), and an `## Implementation Guidelines` section in it is to be followed. Absent when the slice has none.

> **Business rules**: slice.json may carry a top-level `businessRules` (markdown) — the slice's *general* business rules. They are context only: the GWT `specifications[]` are the concrete, stronger source, so derive behaviour and tests from the scenarios. Read the rules first to understand the intent; where a scenario contradicts a rule, follow the scenario and flag the gap (comment or progress note) instead of silently resolving it. A rule no scenario illustrates is a gap too: note it, don't invent behaviour.

> **Chapter info**: if `chapters.json` exists in the context folder (next to `index.json`, the parent of the slice's folder), read it too. Take the entry whose `id` equals the slice's `chapterId`: its `description` (markdown on what the chapter covers) and, for the lane the slice's elements sit in (match their `lane` / `aggregate` to a lane `label`), that lane's `description`. They carry the same weight as the slice documentation — rules, defaults and constraints are requirements, an `## Implementation Guidelines` section is to be followed — and where they conflict with the slice's own `description`, the slice wins. Skip silently when the file, the entry or the descriptions are absent.
> **Comments & description**: each element carries a `comments: string[]` array (board comments) and a `description` field — use them as implementation hints, and resolve consumed comments via `POST <BASE_URL>/api/org/<ORG_ID>/boards/<BOARD_ID>/nodes/<nodeId>/comments/<commentId>/resolve`.

---

## Step 2 — Choose the kind

Take the first row that fits:

| The read model | Kind |
|---|---|
| Is a list across aggregates, or is searched, filtered or sorted | List view |
| Has an ID other than the aggregate's (`productId` in a view of carts) | List view, with that ID as its key or an index on it |
| Is about one aggregate, even when it holds a list (the items of one cart) | Per-key view |

Two `idAttribute` fields where one is the aggregate's ID mean one aggregate with a list inside: a per-key view whose record has the
aggregate's fields and an `IReadOnlyList` of item records. A total over the items belongs to the view, not to each item.

The screens and processors in the read model's `OUTBOUND` dependencies show how it is used. When both kinds would do, choose the
per-key view; it has fewer parts.

## Step 3a — A per-key view

Copy `TicketDetails`:

1. `Abstractions/ReadModels/<View>.cs`: `I<View>Grain : IGrainWithStringKey` with a `[ReadOnly]` method returning `Task<Result<<View>>>`,
   and the view's record.
2. `Grains/ReadModels/<View>Grain.cs`: the grain and its state.
   - `[ImplicitStreamSubscription(<X>Projections.<X>Namespace)]` subscribes it to the aggregate's events (item 3 for a later view). Its key is the
     aggregate's ID.
   - One `On<TEvent>(Apply)` per event, and an `Apply` that returns whether the state changed.
   - `Apply` uses only the event and the state. Don't read the clock or call other grains.
   - Return `NewNotFound` until the first event has arrived. An aggregate whose list is empty exists; return the empty list.
3. **Every per-key view gets its own stream provider.** A provider remembers how far it has read, so a view added to an existing one never
   receives the events from before, and nothing reports it.
   - The aggregate's first view uses `<X>Projections.ProviderName` and `<X>Namespace`, as `TicketDetails` does.
   - Each later view adds its own pair to that class and subscribes to it:

     ```csharp
     public const string CartTotalsProviderName = "CartTotalsProjections";
     public const string CartTotalsNamespace = CartTotalsProviderName + ":" + CartStreams.Category;
     ```

   - Register each provider with an `AddProjectionStreams` line in the Silo's `Program.cs`, and with `AddMemoryStreams` in the silo **and** the client
     of the test fixture.

Continuum skips events that were already applied, so `Apply` doesn't have to.

**One view for many aggregates' events, such as all carts of one customer:** the source aggregate overrides
`GetStreamTargets(object @event)` and returns `StreamTarget.Event(GrainId.Create("<category>", <key>))`, or `StreamTarget.Transaction(...)` for all
events saved together. The view then subscribes to `<ProviderName>:<category>`, with `<key>` as its key. Only events saved after this change are
delivered there, so use a list view when events already exist.

## Step 3b — A list view

Copy `OpenTickets`, for the read-model store in the settings only:

1. `Abstractions/ReadModels/<View>.cs`: the query grain's interface with `Key = "default"` (with Tenancy on, `KeyFor(tenantId)`; see section 9 of the
   conventions), the page record with `MaxSize`, and the item record.
2. `Projections/<View>.cs`: `I<View>Reader` and `I<View>Projection : IEventProjection`. The domain's first list view also needs `<X>ReadModels`.
3. The store:

   | Postgres (`Projections.Postgres`) | RavenDB (`Projections.RavenDB`) |
   |---|---|
   | `<View>/<Item>Row.cs`, and its `DbSet`, key and indexes in the `DbContext` | `<View>/<Item>Document.cs` and `<View>Index.cs` |
   | `<View>/<View>Projection.cs : PostgresProjection<TContext>` | `<View>/<View>Projection.cs : RavenDBProjection` |
   | `<View>/<View>Reader.cs` | `<View>/<View>Reader.cs` |
   | Both registered in `<Domain>PostgresExtensions` | Both registered in `<Domain>RavenDBExtensions` |
   | A migration (below) | None; the Silo creates the index |

4. `Grains/ReadModels/<View>Grain.cs`: the `[StatelessWorker]` query grain. It checks `skip` and `take` and calls the reader.
5. `src/Helpdesk.Subscriptions.Worker/<Domain>/<View>ProjectionSubscription.cs`, plus **both** of these. If you forget the second, the view stays empty:
   - `AddSubscription(<View>ProjectionSubscription.Info, <X>ReadModels.CheckpointStoreName);` in the Worker's `Program.cs`;
   - `"<View>Projection": { "Enabled": true }` under `Continuum:KurrentDB:Subscriptions` in its `appsettings.json`.
6. A stub of the reader in the test fixture (`TicketsCluster` shows one), because the grain needs a reader to start.

Rules for the projection:

- Load the rows of the whole batch in one query, then apply the events in order. One batch can create, change and delete the same row.
- Don't save. The base class saves the rows and the checkpoint together, which is why each batch is applied exactly once.
- In RavenDB, delete with `Delete(session, document)`.
- Store times with `.ToUniversalTime()`.
- Sort by a unique last column, so that pages don't overlap, and index what the reader sorts and filters by.
- Allow a change to a row that doesn't exist; it was deleted earlier or never belonged in the view.

Migration, for Postgres:

```powershell
dotnet tool restore
dotnet ef migrations add <View> --project src/Features/<Domain>/Projections.Postgres
```

Read what it generated. It must contain only this view's changes; the domain's first migration also creates its schema and the
`projection_checkpoints` table. The Silo applies it when it starts.

## Step 4 — Changing a view that already has data

Adding a field to an existing view doesn't fill it for old rows, because the events are already behind the checkpoint. Rebuild it:

- **Per-key view:** it needs two new names. A new `[PersistentState]` name gives it empty state, and a stream provider of its own with a new name
  (`<View>ProjectionsV2`) starts from the first event. With only one of the two, it stays empty or old.
- **List view:** add a new view next to the old one (new class names, table and subscription), switch the query grain to it, then remove
  the old one. A new subscription starts from the first event.

While the app has only local test data, delete that data instead. Record what you did as an `info`.

## Step 5 — The tests

One test per specification: its `given` events go in, and the view must equal its `then`. Also test, with or without specifications:

| Per-key view (`TicketDetailsTests`) | List view (`OpenTicketsProjectionTests`, `OpenTicketsGrainTests`) |
|---|---|
| Each event's effect, comparing the whole view | Each event's effect, comparing the whole page |
| Not found before the first event | Several events for one row in the same batch |
| One event published on the stream reaches the grain | The same batch delivered again changes nothing |
| | Paging order, and invalid `skip` and `take` |

List views are tested on a real database in a container, for the store in the settings only.

## Step 6 — The endpoint, when the slice needs one

Conventions, section 8, says whether it does. With the setting `browserClient`, most slices don't. It is a `GET`: `/things/{id}` for a per-key view, `/things?skip=&take=` for a list.

## Quality gate

```powershell
dotnet build Helpdesk.slnx --nologo -v q
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<View>Tests'                                   # per-key view
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<View>ProjectionTests' '*.<View>GrainTests'    # list view
```

A `*` works only at the start or the end of a filter. No warnings, no failures, and at least one test ran. List view tests need Docker. Then compare with `slice.json` once more: each
read model field, each event that feeds it and each specification is in the code, and nothing else is.

## UI Contract

**Only when handover is on** (the task's `Handover: on` line, else `"handover": true` in `.eventmodelers/config.json`; with it off, skip this section): once the checks pass, invoke the `ui-contract` skill (read contract): it publishes the contract
as the `## UI Contract` section of the slice's feedback-lane markdown node, which the slice export then carries in `slice.json` `notes[]`. Do not restate the format here — the skill owns it.

**Source for this stack:** the grain interface, plus the OpenAPI document of `Helpdesk.API` when the slice has an endpoint.
`../build-state-change/references/ui-contract-from-openapi.md` says how to turn both into the contract.
