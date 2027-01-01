---
name: build-automation
description: Build an AUTOMATION or TRANSLATION slice with Continuum - a grain that receives events from a KurrentDB stream provider and runs a command on another grain, or an entry point for an outside system. Use for slices with processors.
---

# Build Automation Slice

> Before doing anything else, read the slice definition from `.slices/{Context}/{slicename}/slice.json`.
> This file is the **source of truth** for all fields, events, and metadata — never invent
> fields not defined there. Keep this line verbatim; it applies to every stack.

The folder is `.build-kit/.slices/`. Also read `../build-state-change/references/continuum-conventions.md`: names, field types,
errors and host wiring.

---

## What an Automation Slice is

Something happens, and the system runs a command without a person asking for it. The slice has two parts:

- **The command and its events**, built exactly like a state change.
- **The trigger**, usually a small grain in `Automations` that receives the events of one aggregate and calls the command's grain.
  It holds no rules; those stay in the grain that handles the command.

Automations have a stream provider of their own, `<X>Reactors`. It starts at the time the app first runs, so events from before then
don't trigger anything, and rebuilding a view never runs an automation again.

## Step 1 — Read the slice.json

From the slice definition, extract:
- **sliceName** — the slice title
- **context** — the bounded context
- **processors[]** — the reactions this slice implements. Their `dependencies[]` say what they read (`INBOUND`) and which command
  they run (`OUTBOUND`)
- **commands[]** / **events[]** — the command it runs and what that records
- **specifications[]** — test scenarios (given/when/then)

> **Slice documentation**: the slice's own `description` (slice.json, top level — markdown with the general rules and information about the slice) states what the slice covers and which rules apply. Read it before building; its rules, defaults and constraints are requirements like the specifications (never override them, never invent beyond them), and an `## Implementation Guidelines` section in it is to be followed. Absent when the slice has none.

> **Business rules**: slice.json may carry a top-level `businessRules` (markdown) — the slice's *general* business rules. They are context only: the GWT `specifications[]` are the concrete, stronger source, so derive behaviour and tests from the scenarios. Read the rules first to understand the intent; where a scenario contradicts a rule, follow the scenario and flag the gap (comment or progress note) instead of silently resolving it. A rule no scenario illustrates is a gap too: note it, don't invent behaviour.

> **Chapter info**: if `chapters.json` exists in the context folder (next to `index.json`, the parent of the slice's folder), read it too. Take the entry whose `id` equals the slice's `chapterId`: its `description` (markdown on what the chapter covers) and, for the lane the slice's elements sit in (match their `lane` / `aggregate` to a lane `label`), that lane's `description`. They carry the same weight as the slice documentation — rules, defaults and constraints are requirements, an `## Implementation Guidelines` section is to be followed — and where they conflict with the slice's own `description`, the slice wins. Skip silently when the file, the entry or the descriptions are absent.
> **Comments & description**: each element carries a `comments: string[]` array (board comments) and a `description` field — use them as implementation hints, and resolve consumed comments via `POST <BASE_URL>/api/org/<ORG_ID>/boards/<BOARD_ID>/nodes/<nodeId>/comments/<commentId>/resolve`.

---

## Step 2 — Build the command

If the slice's command isn't built yet, build it first with Steps 2 to 6 of `/build-state-change`, including its tests. The command must
be safe to run twice: the second time it fails with `NewAlreadyExists` or `NewFailedPrecondition` instead of recording the event again.

That includes adding a new event to the views that already exist and show it (Step 6 of that skill).

## Step 3 — Find the trigger

| The processor's `INBOUND` dependencies | Trigger |
|---|---|
| An `EVENT` | That event |
| A `READMODEL` | It is the automation's list of things to do. The trigger is the event that adds to that list: look at the read model's own `INBOUND` events. An event that removes from the list isn't a trigger |
| Several `READMODEL`s | One holds the trigger; the others supply the targets or the values. The trigger is the event without which the command would have no reason to run (`Price Changed`, not `Item Added`, for archiving items whose price changed). Record the choice as an `info` |
| Nothing | Something outside the system: Step 5 |

When the read model is fed by an event that comes from outside, the trigger is still that event.

**Where the command's values come from**, in this order: the event; the options (a fixed setting, such as the on-call agent); the read
model, through its grain. A view can be behind the event, so when it doesn't show what the event says yet, throw to try again. That works
only for something you know should be there. A list that is behind looks complete, so a target added a moment ago can be missed; say so
in a comment and an `info`.

## Step 4 — The automation grain

Copy `src/Features/Tickets/Automations/AssignOnCallAgent/TicketAssignerGrain.cs` to `Automations/<AutomationName>/<Processor>Grain.cs`. A processor that
is just called "automation" is named after what it does.

1. `[ImplicitStreamSubscription(<X>Reactors.<X>Namespace)]` on the aggregate **whose events trigger it**. The grain's key is that aggregate's ID.
2. React only to the trigger events. Let all others pass.
3. Check that the event's ID is the grain's key.
4. Run the command inside `CurrentUser.RunAsAutomationAsync(AutomationName, ...)`, so its events show who did it.
5. Handle a failure with `AutomationErrors.IsRetryable`:
   - retryable: log it and **throw**, so the event is delivered again. The exception type needs `[GenerateSerializer]`;
   - otherwise: log it and return. An event that can never succeed must not block the ones after it.
6. Settings go in an options class, bound and validated in the Silo's `Program.cs` and set in the test fixture.
7. The domain's first automation also needs `<X>Reactors` and an `AddReactorStreams` line in the Silo (conventions, section 7).

**Events can be delivered more than once.** Expect it after every restart: the provider saves its position some minutes behind, so the latest
events come again. A command that rejects the second run makes that harmless when the event names its one target. Something outside the event
store, such as an email or a payment, isn't covered by that. Pass the event's ID to the other system as an idempotency key if it takes
one; otherwise record an event when it is done and check for it first.

**One event for many targets** (a price change for every cart with that product):

1. Read **all** pages of targets from the view before you call the first one. The commands remove rows from the view, so reading on in between
   skips targets.
2. Call each one. A grain call can also throw, so wrap each in `Result.Success().BindTry(...)` and treat that as retryable. One failure must not stop
   the others.
3. Throw at the end if any was retryable. Those that succeeded reject the second run.
4. Decide what a repeat does to **targets that came after the event**. The list is read again, so an item added after the price change would be
   archived by it. If that is wrong, skip targets newer than the event's `OccurredAt`, which needs the time each target was added in the view or
   in the aggregate's state. If the model has no such time, say so in a comment and an `info`.

**Many events for one target** (thousands of orders that take their number from one counter): one grain per source would queue up at the
target. Handle them in batches instead, with a `KurrentDBAllStreamCatchupSubscription` in the Subscriptions Worker that groups a batch by target and
makes one call for each. The Worker then needs an Orleans client. The starter has no example; see `OrderNumberIssuer.cs`,
`OrderNumberIssuerSubscription.cs` and the Worker's `Program.cs` in `samples/GetRDone` of the Continuum repository.

## Step 5 — Triggers from outside, and translations

A processor that reads nothing is started by another system: a message, a webhook, a schedule. `sliceType === "TRANSLATION"` is the same
thing with an event of another system. Read `description` and `notes` for how it arrives.

- If they name a source (a queue, a timer), build that. For a schedule, use an Orleans reminder.
- If they don't, build one HTTP endpoint (conventions, section 8), **whatever the HTTP endpoints setting is**, because nothing else could start the
  command. It runs the command inside `CurrentUser.RunAsAutomationAsync`. Record the assumption as an `info`.
- Keep the other system's names and formats in the endpoint. The command and its event use the model's words.
- The endpoint has no sign-in. Say in its comment and in the `info` that it needs protection before it is published.

## Step 6 — The tests

Copy `tests/Features/Tickets/Automations/TicketAssignerTests.cs`. It gives the target its earlier events, publishes the trigger event on the
`<X>Reactors` stream and checks which events were saved.

- One test per specification.
- The trigger event runs the command, with the right values and `automation:<name>` as the user.
- The same event delivered twice records the result once.
- An event for another aggregate, and each event that isn't a trigger, does nothing.
- With several targets: one that fails doesn't stop the others.

An automation that starts from an endpoint needs only the command's tests.

## Quality gate

```powershell
dotnet build Helpdesk.slnx --nologo -v q
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<Command>Tests'
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.<Processor>Tests'    # not for one that starts from an endpoint
```

No warnings, no failures, and at least one test ran in each. Then compare with `slice.json` once more: each command field, event
field and specification is in the code, and nothing else is.

Automations have no UI, so there is no UI contract, and the slice's status is always `Done`.
