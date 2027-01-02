# Continuum build kit for EventModelers

A build kit that turns event models created with EMStudio (eventmodelers) into a .NET backend that uses the
[Continuum](https://github.com/zbarrier/Continuum) framework, and a Blazor web app on top of it.

It has three parts:

- **A starter solution**, `Helpdesk.slnx`, that runs as it is. Its one domain, Tickets, has a worked example of each kind of slice.
- **The build skills**, in `.claude/skills` and `.build-kit`, that tell a coding agent how to build a slice from the board the same way.
- **The UI build kit**, in `src/Web`, that does the same for the screens. You can leave it out. See [The UI build kit](#the-ui-build-kit).

| On the board | In the code |
|---|---|
| Command and events (state change) | A method on an event-sourced Orleans grain, with its events in KurrentDB |
| Read model about one thing (state view) | A projection grain |
| Read model with a list (state view) | A Postgres table or a RavenDB collection, filled by the Subscriptions Worker |
| Automation | A grain that reacts to events and runs a command |
| Screen | A Blazor page with MudBlazor components, built by the UI build kit |

## Run the starter

You need the .NET 10 SDK or later and Docker.

```powershell
dotnet run --project src/Helpdesk.AppHost
```

| What | Where |
|---|---|
| Aspire dashboard | The link with a sign-in token in the console output |
| Web app | https://localhost:7100 |
| API contract | https://localhost:7111/openapi/v1.json |
| KurrentDB events | http://localhost:2113 |
| RavenDB Studio, when RavenDB is the store | http://localhost:18080 |

To try it, open a ticket in the web app, or with the API. The automation then assigns it to the on-call agent:

```powershell
Invoke-RestMethod https://localhost:7111/tickets -Method Post -ContentType application/json -Body '{"title":"Printer on fire","customerEmail":"ann@example.com","priority":"High"}'
Invoke-RestMethod https://localhost:7111/tickets
```

Run the tests with `dotnet test --solution Helpdesk.slnx`.

## Set it up for your app

1. **Rename it**, before you build the first slice. The name must be one PascalCase word:

   ```powershell
   node .build-kit/lib/util/rename-app.cjs Webshop
   ```

2. **Choose the settings** at the top of `.build-kit/CLAUDE.md`: the read-model store, and which slices get HTTP endpoints. When you change
   the store, also change `ReadModels:Store` in `src/Helpdesk.AppHost/appsettings.json`.
3. **Decide whether the app has tenants**, such as several customer companies that must not see each other's data. If it does, ask your
   coding agent to "add sign-in and tenancy by following `.claude/skills/build-state-change/references/tenancy-and-sign-in.md`" now, before any
   slice. The tenant is part of every grain key and stream name, so adding it later means migrating the stored events. It needs sign-in because it
   comes from the signed-in user's `tenant_id` claim. See [Not included](#not-included).
4. **Fill in the domains and aggregates table** in `.build-kit/CLAUDE.md`. The board usually doesn't say which aggregate a command belongs to,
   and it is hard to change once events are stored.
5. **Connect your board.** The `connect` skill asks for the connection details and saves them in `.eventmodelers/config.json`, which git ignores.
   The slices in `.build-kit/.slices` come from the demo board; delete them when you connect your own.
6. **Build a slice.** Start your coding agent in this folder and ask for one slice, such as "build the slice Add Item". Review the result
   before you go on.

`node .build-kit/ralph-claude.js` builds every slice with the status `Planned` on its own. It doesn't ask for permission, and it commits and merges
to `main`. Use it only when the slices you built one by one look right. See `.build-kit/README.md`.

Keep the Tickets domain until you have a slice of each kind yourself, because the skills point the agent at it.

## Projects

| Project | What it does |
|---|---|
| `src/Helpdesk.AppHost` | Starts everything with Aspire, for development |
| `src/Helpdesk.Silo` | Hosts the grains |
| `src/Helpdesk.Subscriptions.Worker` | Fills the list views from KurrentDB. Run exactly one instance |
| `src/Helpdesk.API` | HTTP endpoints that call the grains |
| `src/Web/Helpdesk.Web` | The web app. Its pages run on the server and call the grains |
| `src/Web/Helpdesk.Web.Client` | Pages that run in the browser (WebAssembly) and call the API |
| `src/Features/<Domain>` | One domain: `Abstractions`, `Grains`, `Automations` and `Projections` |
| `src/Helpdesk.ReadModels.Postgres`, `.RavenDB` | What the list views of each store share |
| `src/Helpdesk.SharedKernel`, `src/Helpdesk.ServiceDefaults` | What all domains and hosts share |

**Do you need the API?** Only for pages that run in the browser, for other apps such as a mobile app, and for messages from other systems. The pages in
`Helpdesk.Web` call the grains themselves. The setting **HTTP endpoints** in `.build-kit/CLAUDE.md` says which slices get an endpoint. Its default,
`browserClient`, builds one only for screens with that tag.

**Postgres or RavenDB?** Postgres is the default. The starter has the same list view, Open Tickets, in both, so you can compare them. Your
own slices are built for the one in the settings, and you can remove the other.

## The UI build kit

`src/Web` holds a second build kit, which builds the screens of the board. It has its own instructions and skills, and uses the same board connection.

**Where a page runs.** Every screen becomes a page in `Helpdesk.Web`, which runs on the server. Give a screen the tag `browserClient` on the board, and it
becomes a page in `Helpdesk.Web.Client`, which runs in the user's browser. `Helpdesk.Web.Client` may stay empty. Its code is sent to the user, so never put a
secret in it.

**How a slice moves through both kits**, once handover is on (`"handover": true` in `.eventmodelers/config.json`):

1. You set a slice to `Planned`. The backend kit builds the grain, writes a UI contract to the slice's note on the board, and sets it to `Waiting`.
2. The UI kit takes the slices that are `Waiting`, builds the page and sets them to `Done`.

To build one slice, start your coding agent in `src/Web` and ask for "the UI of the slice Add Item". Or let it build every `Waiting` slice:

```powershell
npm install --prefix src/Web/.build-kit
node src/Web/.build-kit/ralph-claude.js
```

- **Run one kit at a time** in a checkout. Both switch branches and commit. Use a second clone to run them side by side.
- **When you add the tag `browserClient` to a screen later**, set its slices back to `Planned`, so the backend kit builds the endpoints. Delete the old page in
  `Helpdesk.Web` yourself.
- **Tests** are in `tests/Web`, for both web projects, and need no Docker. They don't run in a browser, so look at new pages yourself.
- **Colors and fonts** are in `src/Web/Helpdesk.Web.Client/Layout/HelpdeskTheme.cs`. To let the agent follow your style guide, ask it in `src/Web` to
  "save our style guide". A slice on the board with only a screen becomes the layout around all pages.
- **A `browserClient` page shows "Loading..." until the browser has started it.** That takes about a second with `dotnet run`. Started from Visual Studio
  (F5), it can take 5 to 15 seconds, because Visual Studio's hot reload and debugging tools slow it down.

**To leave it out**, delete `src/Web` and `tests/Web`, their lines in `Helpdesk.slnx`, and the web app's reference and lines in `src/Helpdesk.AppHost`.

More in [src/Web/.build-kit/README.md](src/Web/.build-kit/README.md).

## Not included

- **Sign-in.** Every event is recorded as done by `anonymous`, and anyone who can reach the web app or the API can use it. Add authentication before you
  publish it.
- **Tenants.** The app has one. Add tenancy before you store events you want to keep.

Both are optional. [tenancy-and-sign-in.md](.claude/skills/build-state-change/references/tenancy-and-sign-in.md) describes how to add them. The steps
come from adding both to a copy of this starter, where users of one tenant couldn't reach another's tickets, with Postgres or RavenDB. Sign-in
without tenants and an external identity provider weren't tried. The file lists the cases to test in your own app.

You can add sign-in later without changing the slices' use of the current user, but events stored before then keep `anonymous` as their user.
