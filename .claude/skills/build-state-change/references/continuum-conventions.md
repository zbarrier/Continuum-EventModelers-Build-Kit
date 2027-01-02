# Continuum conventions

Shared by `build-state-change`, `build-state-view` and `build-automation`. The skills say what to build and in which
order; this file says how things are named, typed and wired in this repository.

The **Tickets** domain (`src/Features/Tickets`, `tests/Features/Tickets`) is the worked example. It compiles and its tests
pass, so when this file and the code disagree, follow the code. Copy its shape, not its business rules.

## 1. Settings

The settings block at the top of `.build-kit/CLAUDE.md` decides what gets generated. Read it before you build.

| Setting | Effect |
|---|---|
| Tenancy | `on`: follow section 9 |
| Identity | `on`: follow section 10 |
| Read-model store | Which store a list view is built in. Build only that one, even though the Tickets example shows both |
| HTTP endpoints | `browserClient`: only slices with a screen tagged `browserClient` get an endpoint. `on`: every state change and state view. `off`: none (section 8) |
| State machine | Use one only when the model shows a lifecycle status, such as Open, Assigned, Closed |

The same file has the **domains and aggregates** table. Boards usually export `"aggregate": "default"`, so the table is
where you find which domain a context belongs to and which aggregate handles a command. If a command isn't listed:

1. Use the slice's `aggregate` or `aggregates` value when it is not `default`.
2. Otherwise use the entity its events are about (`Cart Created`, `Item Added` with the cart's `aggregateId` → `Cart`).
3. Add the row to the table and record the choice with `npx @eventmodelers/cli info "..." --kind decision`.

## 2. Where files go

```text
src/Features/<Domain>/
  Abstractions/              grain interfaces, commands, responses, events, value objects, read model records
	ValueObjects/<Type>.cs
	<X>Aggregate/I<X>Grain.cs, <X>Streams.cs
	<X>Aggregate/Slices/<Slice>.cs
	ReadModels/<View>.cs
  Grains/
	<X>Aggregate/<X>Grain.cs
	<X>Aggregate/Slices/<Slice>.cs
	ReadModels/<View>Grain.cs, <X>Projections.cs
  Automations/               <X>Reactors.cs, <AutomationName>/<Processor>Grain.cs
  Projections/               I<View>Reader and I<View>Projection, the same for every store
  Projections.Postgres/      rows, projections, readers, DbContext, Migrations
  Projections.RavenDB/       documents, indexes, projections, readers
src/Helpdesk.Silo/                  hosts the grains
src/Helpdesk.Subscriptions.Worker/  runs the list projections: <Domain>/<View>ProjectionSubscription.cs
src/Helpdesk.API/                   endpoints: <Domain>/<X>Endpoints.cs
tests/Features/<Domain>/            <X>Aggregate/<Slice>Tests.cs, ReadModels/, Automations/
```

Besides its own files, a slice may change only the shared files it has to register in: the aggregate's `<X>Grain.cs`, the
host `Program.cs` and `appsettings.json` files, the test fixture and event factory, and the domain's `DbContext`,
migrations and registration extensions. It may also add a new event to a view that already exists, and make another slice's
state `Handle` keep a value its own command needs; the state is rebuilt from the events, so that also works for old ones.
Never change another slice's rules or events, `Helpdesk.SharedKernel`, `Helpdesk.ReadModels.*` or
`Helpdesk.ServiceDefaults` to make a slice work.

## 3. Names

- Turn board titles into PascalCase: `Add Item` → `AddItem`, `cart items` → `CartItems`. Slice names are case-insensitive.
- `AddItem` gives `AddItemAsync`, `AddItemCommand`, `AddItemResponse`, `AddItem.cs` and `AddItemTests.cs`.
- Events keep the board's name in the past tense: `ItemAdded`.
- Serialized types carry `[Alias("<Domain>.<TypeName>.V1")]`. An event also carries `[DomainEventType("<Domain>.<TypeName>.V1")]`
  with the same text. That name is stored in KurrentDB, so **never change it** once events exist.
- Number `[Id(n)]` from 0 in each type and never reuse a number.
- A grain type is camelCase and unique across all domains. For an aggregate it is also the stream category.

## 4. Fields

| Board type | C# type in commands, events and read models |
|---|---|
| `UUID` | `string`, checked as a GUID by a value object |
| `String` | `string` |
| `Int`, `Integer` | `int` |
| `Long` | `long` |
| `Decimal` | `decimal` |
| `Double` | `decimal` for money, otherwise `double` |
| `Boolean` | `bool` |
| `Date` | `DateOnly` |
| `DateTime` | `DateTimeOffset` |
| `Custom` | a nested record built from `subfields` or `schema` |

- `cardinality: "List"` → `IReadOnlyList<T>`. `optional: true` → nullable.
- **The aggregate's own ID is the grain key**, not a command parameter. It is usually `aggregateId`, or the field named after
  the aggregate, such as `cartId`. Events do carry it, as `<X>Id` on the aggregate's base event, and read models return it
  as `<X>Id`.
- `initiatedBy` and `occurredAt` come from `DomainEvent`. Never accept the user from a command or a request; use
  `CurrentUser.InitiatedBy`.
- `generated: true` → the grain creates the value.
- `mapping` is a hint for where a field's value comes from. When it contradicts the field's own name (`itemId` mapped to
  `productId`), go by the name and record an `info`.
- When the same field has different types on two elements, use the stricter one (`UUID` over `String`) and record an `info`.
- **An event field with no source** (not in the command, not in the state, not generated): if it is an ID or a time, generate
  it. Otherwise make it nullable, leave it `null`, say so in a one-line comment and record an `info`. Never invent a value.

## 5. Value objects

Every command value is checked by a value object with a private constructor and a static `Create` that returns
`Result<T>`. `TicketId`, `TicketTitle` and `TicketPriority` are examples. A `bool`, or a number without limits, needs none.

- Put each one in its own file in the domain's `Abstractions/ValueObjects` folder, also when it is made of several values.
  Look there and in `Helpdesk.SharedKernel/ValueObjects` (`UserId`, `EmailAddress`) first, and reuse a type that fits.
- The folder isn't part of the namespace: use `Helpdesk.<Domain>.Abstractions`, as the examples do.
- When the folder gets hard to scan, at about 40 files, group new types in subfolders by topic, such as `ValueObjects/Documents`.

For a number the model says can't be negative:

```csharp
[Alias("Carts.ItemPrice.V1"), GenerateSerializer, Immutable]
public sealed record ItemPrice : DecimalValueObject<ItemPrice>
{
	private ItemPrice(decimal value) : base(value) { }

	public static Result<ItemPrice> Create(decimal? value, string propertyName = nameof(ItemPrice))
		=> Result.NotNull(value, propertyName)
			.GreaterThanOrEqual(0m, propertyName)
			.Map(price => new ItemPrice(price));
}
```

Base types: `String`, `Int32`, `Int64`, `Decimal`, `Double`, `Guid`, `DateOnly`, `DateTimeOffset` and `TimeSpan`, each
followed by `ValueObject<T>`. Checks on `Result`: `NotNull`, `NotNullOrWhitespace`, `NotEmpty`, `MinLength`, `MaxLength`,
`LengthBetween`, `MatchesRegularExpression`, `IsEmail`, `IsGuidAndNotEmpty`, `GreaterThan`, `GreaterThanOrEqual`,
`LessThan`, `LessThanOrEqual`, `InclusiveBetween`, `ScalePrecision`.

Only add limits the model states. Two are always allowed because the value would make no sense without them: text that isn't
optional is not blank, and an ID is a GUID.

An aggregate's ID gets a `Format(Guid)` method. Always build grain keys with it, so one aggregate never has two keys.

## 6. Errors

Commands and queries return `Result<T>`; they don't throw for a rule that isn't met.

| Situation | Error | HTTP status |
|---|---|---|
| A value is invalid | `ValidationError` from the value object | 422 |
| A query argument is invalid | `RequestErrors.NewInvalidArg(...)` | 422 |
| The thing doesn't exist | `RequestErrors.NewNotFound(...)` | 404 |
| It already exists | `RequestErrors.NewAlreadyExists(...)` | 409 |
| The current state doesn't allow it, or valid values don't go together | `RequestErrors.NewFailedPrecondition(...)` | 400 |

Write messages for the person who reads them. A specification with an error in its `then` gets exactly one of these.

## 7. A new domain

Do this only when the table in `.build-kit/CLAUDE.md` names a domain that has no folder yet.

1. Copy the project files of Tickets, renamed: `Abstractions`, `Grains`, `Automations`, `Projections`, the
   `Projections.<store>` in the settings, and `tests/Features/<Domain>`. Leave out `Automations` and the projection projects
   until a slice needs them, and remove the references to them, and the test packages only they use, from the copied project
   files. The Tickets tests cover both stores; keep the one in the settings.
2. Add them to `Helpdesk.slnx` (the file is indented with tabs), and add project references: the Silo references everything,
   the Worker references the projection projects, the API references `Abstractions`, the tests reference what they test.
3. Write `<X>Streams` (`Category`, `Prefix`), `I<X>Grain`, the base event, `<X>Grain` and its state.
4. In the Silo's `Program.cs`, once the first view or automation needs it, add
   `AddProjectionStreams(silo, <X>Projections.ProviderName, <X>Streams.Prefix)` or
   `AddReactorStreams(silo, <X>Reactors.ProviderName, <X>Streams.Prefix)`. Every per-key view has a provider of its own
   (`build-state-view`, Step 3a); the automations of one aggregate share `<X>Reactors`. Register the domain's read models next
   to Tickets' in the Silo and in the Worker.
5. In the tests, copy `TicketsCluster`, `TicketEvents`, `TicketEventTypeMapTests` and, once there is a view or automation,
   `TicketStreamPublisher`. List views also need `ReadModels/ReadModelDatabase`. Keep only the parts the new domain uses.

A second aggregate in an existing domain needs its own `<X>Aggregate` folders and `<X>Streams`, and its own `<X>Projections`
or `<X>Reactors` once it has a per-key view or an automation. Give the stream publisher in the tests the prefix and category
as parameters. Pass several prefixes to one provider when a view needs events from more than one aggregate.

Keep the Tickets domain until your app has a slice of each type of its own, because the skills point at it.

## 8. HTTP endpoints

`src/Helpdesk.API/Tickets/TicketEndpoints.cs` shows a command, a list and a single item.

**Does this slice need one?** The setting decides, not handover:

- `on`: yes, for every state change and state view.
- `off`: no. If a screen has the tag `browserClient`, say so with `npx @eventmodelers/cli info "..." --kind limitation`.
- `browserClient`: only if a screen that uses the command or read model has that tag. Check them all:
  1. The slice's own `screens[]`. `tags` holds texts or objects with a name; ignore upper and lower case.
  2. Screens of **other** slices: a command's `INBOUND` and a read model's `OUTBOUND` dependencies with `elementType: "SCREEN"`. Look each one up by its
     `id` in the `screens[]` of the other slices, or with `get_node` when no slice has it.
  3. When there are no tags at all: a UI prompt (`codeGen.uiPrompts`) that says `browserClient` counts as the tag.

An endpoint that exists stays when its tag is removed. Mention it, because something else may use it.


- One endpoint calls one grain method. Rules stay in the grain.
- A state change is a `POST`, a state view is a `GET`.
- Request and response bodies are records in the endpoints file. Their property names equal the slice's field names. Never
  return the raw `Changes` of a command response.
- Return `ToCreatedHttpResult`, `ToOkHttpResult` or `ToNoContentHttpResult`; a failed result becomes problem details.
- Set `.WithName` and `.WithSummary`, and declare every error status it can return: `.ProducesValidationProblem(422)` for
  invalid values and `.ProducesProblem(404)` and so on. OpenAPI can't find these in the code.
- Map a new domain's endpoints in the API's `Program.cs`.
- Build the grain key with `<X>Id.Format`, from a `{id:guid}` route parameter.

The starter has no sign-in, so its endpoints are open to anyone who can reach them. Don't publish them before Identity is
on or something in front of them checks the caller.

## 9. Tenancy (optional)

Not built into the starter. Turning it on changes every grain key, so do it **before** the first real event is stored, as its
own task and not as part of a slice: follow `tenancy-and-sign-in.md`. It needs Identity, because the tenant comes from the
signed-in user.

Once it is on, every slice follows these rules. They replace what the skills say about keys:

- **Keys are `{TenantId}|{Id}`.** Build and read them with `TenantKey.Create`, `Split` and `TrySplit` from
  `Continuum.Orleans.Tenancy`. A key without `|` has no tenant, and isn't protected.
- **Aggregate IDs** derive from `TenantKeyValueObject<T>`. `Create` also takes the tenant and checks it with
  `.IsTenantGuidKey(tenantId ?? string.Empty, propertyName)`; `null` there would mean a key without a tenant. `Format` takes the
  tenant and the GUID. A command starts with `<X>Id.Create(this.GetPrimaryKeyString(), CurrentUser.TenantId)`.
- **A list view's grain key** is `TenantKey.Create(tenantId, "default")`, not `"default"` and not only the tenant ID. Give the
  interface a `KeyFor(tenantId)` instead of `Key`. The grain takes the tenant from its key and passes it to the reader.
- **A list view stores `TenantId`**, taken from the aggregate's ID in the event. It is first in every index, and **every** query
  filters by it, totals too. In RavenDB, index it with `FieldIndexing.Exact` and query with `exact: true`, because RavenDB otherwise
  ignores case.
- **An automation** takes the tenant from its own key and passes it to `CurrentUser.RunAsAutomationAsync`.
- **Endpoints** take the tenant from `CurrentUser.TenantId`, never from the route, query or body, and leave it out of responses and
  the `Location` header. Another tenant's item is a 404.
- **Tests** check that a user of another tenant can't run the command and doesn't see the item in the view.

Worked example with more roles: `samples/GetRDone` in the Continuum repository.

## 10. Identity (optional)

Not built into the starter. Also its own task: follow `tenancy-and-sign-in.md`.

Once it is on, every slice follows these rules:

- Put `[Authorize]` on aggregate grains and view grains, and `.RequireAuthorization()` on endpoints or their group. Declare
  `.ProducesProblem(401)` and `.ProducesProblem(403)` there too.
- Keep using `CurrentUser.InitiatedBy`. It is the signed-in user, and `null` when there is none, so the command fails.
- An automation has no signed-in user, so it must run its command inside `CurrentUser.RunAsAutomationAsync`.
- Roles come from the token. Only check one when the model says who may run the command.

## 11. Commands

```powershell
dotnet build Helpdesk.slnx --nologo -v q
dotnet test --solution Helpdesk.slnx --no-build --filter-class '*.AddItemTests'  # one class
dotnet test --solution Helpdesk.slnx --no-build                                  # everything; needs Docker
dotnet run --project src/Helpdesk.AppHost                                        # the app; needs Docker
```

The build must have no warnings. A filter that matches no tests is a failure, not a pass. The test classes of a slice are named
after its command, view or processor, not always after the slice; the skill's quality gate lists them. An events-only slice has
no test class; run the tests of the command that records its event.
