# UI contract from the API's OpenAPI document

`Helpdesk.API` generates an OpenAPI 3 document from its endpoints. The `ui-contract` skill publishes one operation of it.
Take the operation from the document; don't write it by hand.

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
