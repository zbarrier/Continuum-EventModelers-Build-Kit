---
name: build-state-change
description: Build a STATE_CHANGE slice with Continuum - a command handled by an event-sourced Orleans grain, which validates it against state replayed from KurrentDB and records new events. Use for slices with commands and no processors.
---

# Build State Change Slice

> Before doing anything else, read the slice definition from `.slices/{Context}/{slicename}/slice.json`.
> This file is the **source of truth** for all fields, events, and metadata — never invent
> fields not defined there. Keep this line verbatim; it applies to every stack.

The folder is `.build-kit/.slices/`. Also read `references/continuum-conventions.md` next to this file: names, field types,
value objects, errors and host wiring.

---

## What a State Change Slice is

One method on an aggregate's grain. The grain's key is the aggregate's ID, and its events are one KurrentDB stream,
`{category}-{id}`. Continuum replays them into the grain's state, so the method can:

1. turn the command's values into value objects;
2. check the rules against the state;
3. apply one or more events in a stream transaction, which appends them together or not at all;
4. return the changes and the new version, or an error.

The state holds only what later commands need to decide. What people read belongs in a state view.

## Step 1 — Read the slice.json

From the slice definition, extract:
- **sliceName** — the slice title
- **context** — the bounded context
- **commands[]** — list of commands with their data fields
- **events[]** — list of events emitted by each command
- **specifications[]** — test scenarios (given/when/then)
- **dependencies[]** of each command — its `OUTBOUND` `EVENT` entries are every event it records. An event that isn't in this
  slice's `events[]` is in a slice of its own: find that `slice.json` in the same context folder, read the event's fields
  there and build the event **with this command**. Building the event's own slice later then finds nothing left to do.

> **Slice documentation**: the slice's own `description` (slice.json, top level — markdown with the general rules and information about the slice) states what the slice covers and which rules apply. Read it before building; its rules, defaults and constraints are requirements like the specifications (never override them, never invent beyond them), and an `## Implementation Guidelines` section in it is to be followed. Absent when the slice has none.

> **Business rules**: slice.json may carry a top-level `businessRules` (markdown) — the slice's *general* business rules. They are context only: the GWT `specifications[]` are the concrete, stronger source, so derive behaviour and tests from the scenarios. Read the rules first to understand the intent; where a scenario contradicts a rule, follow the scenario and flag the gap (comment or progress note) instead of silently resolving it. A rule no scenario illustrates is a gap too: note it, don't invent behaviour.

> **Chapter info**: if `chapters.json` exists in the context folder (next to `index.json`, the parent of the slice's folder), read it too. Take the entry whose `id` equals the slice's `chapterId`: its `description` (markdown on what the chapter covers) and, for the lane the slice's elements sit in (match their `lane` / `aggregate` to a lane `label`), that lane's `description`. They carry the same weight as the slice documentation — rules, defaults and constraints are requirements, an `## Implementation Guidelines` section is to be followed — and where they conflict with the slice's own `description`, the slice wins. Skip silently when the file, the entry or the descriptions are absent.
> **Comments & description**: each element carries a `comments: string[]` array (board comments) and a `description` field — use them as implementation hints, and resolve consumed comments via `POST <BASE_URL>/api/org/<ORG_ID>/boards/<BOARD_ID>/nodes/<nodeId>/comments/<commentId>/resolve`.

---

## Step 2 — Find the aggregate

Look up the command in the **domains and aggregates** table of `.build-kit/CLAUDE.md` (conventions, section 1). Then:

| Situation | Do |
|---|---|
| The domain has no folder | Conventions, section 7, then Step 3 |
| The domain exists, the aggregate doesn't | Step 3 |
| The aggregate exists | Step 4 |

## Step 3 — A new aggregate

Create `<X>Id`, `<X>Streams`, `I<X>Grain : IEventDrivenGrain`, the base event `<X>Event : DomainEvent` with `[Id(0)] <X>Id`, and the
grain with its state. Copy them from the Tickets domain:

- `Abstractions/ValueObjects/TicketId.cs`, `Abstractions/TicketAggregate/TicketStreams.cs` and `ITicketGrain.cs`
- `Grains/TicketAggregate/TicketGrain.cs`

**With a lifecycle status in the model**, keep `EventDrivenStateMachineGrain` as `TicketGrain` has it: a `<X>Status` enum starting with
`None`, a `<X>Command` enum and `Permit` rules.

**Without one**, use the simpler base classes. Don't invent a status:

```csharp
[GrainType(CartStreams.Category)]
[LogConsistencyProvider(ProviderName = HelpdeskStorage.EventLogProvider)]
public sealed partial class CartGrain : EventDrivenGrain<CartState, CartEvent>, ICartGrain
{
    private readonly Func<Exception, Error> _grainCallErrorHandler;

    public CartGrain(IServiceProvider serviceProvider, ILogger<CartGrain> logger)
        : base(serviceProvider, HelpdeskStorage.KurrentDBConnectionName)
        => _grainCallErrorHandler = ex => GlobalGrainErrorHandler.Default(ex, logger);
}

/// <summary>What the cart's commands need to decide.</summary>
[GenerateSerializer]
public sealed partial class CartState : EventDrivenState<CartState, CartEvent>
{
    public CartState()
    {
        On<CartCreated>(Handle);
        On<ItemAdded>(Handle);
    }

    [Id(0)] public bool IsCreated { get; private set; }
    [Id(1)] public HashSet<string> ItemIds { get; private set; } = [];
}
```

## Step 4 — The contract

`src/Features/<Domain>/Abstractions/<X>Aggregate/Slices/<Slice>.cs`, like `Slices/AssignTicket.cs`. It holds:

- the grain method, on `public partial interface I<X>Grain`;
- `<Slice>Command`, with the command's fields except the aggregate's ID (conventions, section 4);
- `<Slice>Response(IReadOnlyList<IChange> changes, int version) : CommandResponseWithChangesBase(changes, version)`;
- each event, with every field the board gives it as `[Id(n)] public required ... { get; init; }`. A field that is optional or has no source is
  nullable and not `required` (conventions, section 4).

If an event already exists because another command records it too, reuse it.

A field the model gives an event **that is already stored** can't be `required`: old events don't have it. Make it nullable and
handle `null`. If the meaning of the event changed, add a `V2` event and keep handling `V1`.

## Step 5 — The behavior

`src/Features/<Domain>/Grains/<X>Aggregate/Slices/<Slice>.cs`, like `Slices/AssignTicket.cs`. It holds the grain method and the
state's `Handle` for each new event.

```csharp
public async Task<Result<AddItemResponse>> AddItemAsync(AddItemCommand command)
{
    return await Result.Success().BindTry(async () =>
    {
        return await Result.CombineForValidation(
                CartId.Create(this.GetPrimaryKeyString()).Deconstruct(out var cartId),
                UserId.Create(CurrentUser.InitiatedBy, nameof(ItemAdded.InitiatedBy)).Deconstruct(out var initiatedBy),
                ItemId.Create(command.ItemId, nameof(AddItemCommand.ItemId)).Deconstruct(out var itemId))
            .Ensure(() => !State.ItemIds.Contains(itemId!),
                () => RequestErrors.NewAlreadyExists("The item is already in the cart."))
            .BindWithStreamTransaction(this, transaction =>
            {
                var now = DateTimeOffset.UtcNow;
                if (!State.IsCreated)
                {
                    transaction.Apply(new CartCreated { CartId = cartId!, InitiatedBy = initiatedBy!, OccurredAt = now });
                }
                transaction.Apply(new ItemAdded { CartId = cartId!, ItemId = itemId!, InitiatedBy = initiatedBy!, OccurredAt = now });
            })
            .Map(response => new AddItemResponse(response.Changes, response.Version));
    }, _grainCallErrorHandler);
}
```

- Validate every value first, so the caller gets all invalid values at once. Then check the rules, in the order a person would
  want to hear about them: does it exist, is it already done, does its state allow it.
- Rules come from the specifications, the descriptions and the state machine. The guards that need no specification are the ones
  without which the event would be untrue: a thing must exist before it changes, and an ID is created once.
- When a command has two events and the first creates the aggregate, apply the first only if the aggregate is new.
- With a state machine, check `State.StateMachine.CanFire(...)`. **Never call `Fire`**; the event's `Handle` sets `Status`.
- `Handle` only assigns state. It must not check rules, throw, or read the clock, because it runs on every replay.
- Call other services and grains before the transaction, not inside it.
- Register each new event in the state (`On<TEvent>(Handle)`) in `<X>Grain.cs`. Also add the status and command there when the
  aggregate has a state machine.

**When a command changes two aggregates**, prefer one command and an automation. If the model needs both to change together or not
at all, Continuum can do it: `await transaction.PrepareAsync(GrainFactory.GetGrain<IOtherGrain>(id).AsReference<ITransactionParticipant>(), new
OtherCommand(...))`. The participant opts in with `OnTransaction<TCommand>(handler)`, and the grain that coordinates must apply at least one event
of its own. See `src/Domain.Orleans/README.md` in the Continuum repository; the starter has no example.

## Step 6 — The tests

`tests/Features/<Domain>/<X>Aggregate/<Slice>Tests.cs`, like `AssignTicketTests.cs`. Without a state machine, the base class is
`EventDrivenGrainTestHarness<I<X>Grain, <X>Grain, <X>State, <X>Event>`.

- One test per specification, named after it: its `given` events go in `Given`, its `when` command in `When` (once per test),
  its `then` in `Then<TResponse>`, `ThenError<TError>` or `ThenNoChanges`. Use the specification's example values.
- The happy path compares the whole event, so a field that was forgotten fails the test.
- One test per guard, and one per value object with an invalid value. Write these even when the model has no specifications.
- Add a factory for each new event to `<X>Events.cs`, and a line to `<Domain>EventTypeMapTests`.

**Views that already exist.** When the model lists a new event as an `INBOUND` dependency of a view that is already built, add it to that view now, with a
test. Nothing else will: the view's own slice is done. Find them by searching the other slices' `readmodels[].dependencies` for the event.

## Step 7 — The endpoint, when the slice needs one

Conventions, section 8, says whether it does. With the setting `browserClient`, most slices don't. A command that creates the aggregate creates its ID in the
endpoint and returns it, as `OpenTicket` does, unless the request already has the ID.

## Quality gate

```powershell
dotnet build Helpdesk.slnx --nologo -v q
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<Slice>Tests'
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*EventTypeMapTests'
```

No warnings, no failures, and at least one test ran. Then compare with `slice.json` once more: each command field, each event
field and each specification is in the code, and nothing else is.

## UI Contract

**Only when handover is on** (the task's `Handover: on` line, else `"handover": true` in `.eventmodelers/config.json`; with it off, skip this section): once the checks pass, invoke the `ui-contract` skill (write contract): it publishes the contract
as the `## UI Contract` section of the slice's feedback-lane markdown node, which the slice export then carries in `slice.json` `notes[]`. Do not restate the format here — the skill owns it.

**Source for this stack:** the grain interface, plus the OpenAPI document of `Helpdesk.API` when the slice has an endpoint.
`references/ui-contract-from-openapi.md` says how to turn both into the contract.
