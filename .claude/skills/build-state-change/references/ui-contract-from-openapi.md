# UI contract from the grain and the OpenAPI document

The `ui-contract` skill publishes the grain part for every slice, and one operation of the OpenAPI document for a slice with an endpoint. Skip everything
about the document when the slice has no endpoint.

## The grain part

Write it from the code: the interface and its records in `Abstractions`, and the errors from the rules in the grain.

A command:

```yaml grain-contract
interface: Helpdesk.Tickets.Abstractions.TicketAggregate.ITicketGrain
key: TicketId.Format(ticketId)
method: CloseTicketAsync(CloseTicketCommand command)
command: no properties
response: nothing the UI needs
errors:
  - NotFound: The ticket was not found.
  - FailedPrecondition: The ticket is already closed.
```

A view:

```yaml grain-contract
interface: Helpdesk.Tickets.Abstractions.ReadModels.IOpenTicketsGrain
key: IOpenTicketsGrain.Key
method: GetTicketsAsync(int skip, int take)
parameters:
  take: 1 to 100
response:
  tickets: list of ticketId, title, priority, assignedTo (optional), openedAt
  totalCount: int
errors:
  - InvalidArg: skip or take is out of range.
freshness: follows its events with a short delay
```

- `key` says what the caller passes to `GetGrain`. For a command that creates something, add `created by the caller`.
- List a command's properties with their types under `command`, and say which are optional or have fixed options.
- List every error the method returns, with its text. For invalid values of a command, write `Validation` and the properties that can be invalid.

## Get the document

It is served only in Development, at `https://localhost:7111/openapi/v1.json`.

1. Build first. Then start the app with `dotnet run --project src/Helpdesk.AppHost` as a background process. It needs Docker.
2. Wait until the URL answers, then save the document outside the repository.
3. Stop the app again. Also stop it when a step fails.

If Docker isn't available, use the fallback in Step 1.2 of the `ui-contract` skill: read the endpoint's code and write the
equivalent operation. Say so with `npx @eventmodelers/cli info "..." --kind note`.

## Turn it into the contract

1. Take `paths["<route>"]` for the slice's route and keep only its verb: `post` for a state change, `get` for a state view.
2. Replace every `$ref` with the schema it points to in `components.schemas`, including nested ones. The contract holds one
   operation, so a reference would point to nothing.
3. Remove `tags`. Keep `operationId`, `summary`, `description`, `parameters`, `requestBody` and all `responses`.
4. Write it as YAML with 2 spaces, with the path as the only top-level key.

## Check it

| Check | If it fails |
|---|---|
| Request and response property names equal the slice's field names. The aggregate's ID may be in the path instead | Fix the request or response record |
| Every error the grain method returns has a status | Add `.ProducesProblem(...)` or `.ProducesValidationProblem(422)` to the endpoint |
| Numbers have type `integer` or `number`, not also `string` | Keep the strict number handling in the API's `Program.cs` |
| `summary` says what the endpoint is for | Add `.WithSummary(...)` |

Problem details responses share one schema. Inline it once per status; the UI needs `title`, `status`, `detail` and, for a
422 from a command, `errors` keyed by field name.
