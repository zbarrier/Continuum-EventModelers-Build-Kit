# Add sign-in and tenancy

A one-time task, not part of a slice. Do it before the first real event is stored: tenancy changes every grain key and stream name, and
events stored under the old keys can't be reached afterwards. The rules slices follow once it is done are in sections 9 and 10 of
`continuum-conventions.md`.

These steps are written from a trial that added both together to a copy of the starter, with JWT bearer tokens and both read-model stores. Sign-in
without tenancy, and sign-in with an external identity provider, weren't tried. For sign-in only, leave out the tenant parts.

This task may change `Helpdesk.SharedKernel` and the Tickets domain, which slices may not.

## 1. Packages

| Package | Version | Project |
|---|---|---|
| `ManagedCode.Orleans.Identity.Core` | 10.4.6 | `Helpdesk.SharedKernel` |
| `ManagedCode.Orleans.Identity.Server` | 10.4.6 | `Helpdesk.Silo` |
| `Orleans.Multitenant` | 5.0.1 | `Helpdesk.Silo` |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.16 | `Helpdesk.API` |

Also reference `Microsoft.Bcl.Cryptography` in the API. `JwtBearer` otherwise brings in a version with a known vulnerability, and the build warns.

## 2. The current user (`Helpdesk.SharedKernel/CurrentUser.cs`)

Orleans carries the user with each grain call, in the request context. `CurrentUser` reads both the user and the tenant from it:

```csharp
private static ClaimsPrincipal? Principal
	=> RequestContext.Get(OrleansIdentityConstants.USER_CLAIMS) is ClaimsPrincipal { Identity.IsAuthenticated: true } user ? user : null;

public static string? InitiatedBy => Principal is { } user ? UserIdOf(user) : null;        // the sub claim
public static string? TenantId => Principal is { } user ? TenantIdOf(user) : null;         // the tenant_id claim

public static void SignIn(ClaimsPrincipal user) => RequestContext.Set(OrleansIdentityConstants.USER_CLAIMS, user);
```

- Remove `Anonymous`. A command without a user must fail, which `UserId.Create(null)` does.
- `UserIdOf` and `TenantIdOf` return `null` unless there is exactly one claim with a value.
- `TenantIdOf` also returns `null` unless the value is up to 64 lowercase letters, digits and single hyphens
  (`\A[a-z0-9]+(-[a-z0-9]+)*\z`). That keeps out the key separator `|`. It also keeps out uppercase, because RavenDB ignores case in document IDs, so
  `ACME` could read the documents of `acme`.
- `RunAsAutomationAsync` gets a `tenantId` parameter, and signs in a principal with `sub` = `automation:<name>` and that `tenant_id`. Give its
  `ClaimsIdentity` an authentication type, or it doesn't count as signed in.

## 3. The Silo

```csharp
builder.Services.AddAuthorization();   // the Silo doesn't start without it once AddOrleansIdentity is called
builder.UseOrleans(silo =>
{
	silo.AddOrleansIdentity();         // checks [Authorize] on grains
	silo.AddMultitenantCommunicationSeparation();                  // calls between grains
	silo.AddIncomingGrainCallFilter<ClientCallTenantFilter>();     // calls from the API
```

`AddMultitenantCommunicationSeparation` doesn't check calls from an Orleans client, so the API's calls need a filter of their own. Start from
`ClientCallTenantFilter.cs` in Continuum's `samples/GetRDone`, with one change: the sample lets a key without a tenant through. Reject it, or a
grain whose author forgot the tenant is shared by all tenants:

```csharp
if (CurrentUser.TenantId is not { } userTenantId
	|| !TenantKey.TrySplit(targetId.Key.ToString(), out var targetTenantId, out _)
	|| !string.Equals(userTenantId, targetTenantId, StringComparison.Ordinal))
{
	throw new UnauthorizedAccessException($"The current user may not call {targetId}.");
}
```

Put both registrations in one extension method in the Silo project, so the tests' cluster can use the same one.

The plain KurrentDB event log keeps working, since the tenant is in the stream's name. Use
`silo.Services.AddMultitenantKurrentDBBasedLogConsistencyProvider(name, (tenantId, options) => { }, ob => ob.Configure(...))` only when tenants
need different settings.

**The Silo trusts its clients.** It doesn't check the token itself, so anything that can join the cluster can claim to be any user. Keep the
Silo's ports and the clustering storage private.

## 4. The API

```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
	options.MapInboundClaims = false;                             // or sub gets another name
	options.TokenValidationParameters.ValidateIssuer = true;      // ASP.NET turns these two off when the settings name none
	options.TokenValidationParameters.ValidateAudience = true;
});
services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder()
	.RequireAuthenticatedUser()
	.RequireAssertion(context => CurrentUser.TenantIdOf(context.User) is not null
		&& CurrentUser.UserIdOf(context.User) is { } userId
		&& !userId.StartsWith("automation:", StringComparison.OrdinalIgnoreCase))   // no one may pose as an automation
	.Build());
```

```csharp
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>     // passes the user on to the grains
{
	CurrentUser.SignIn(context.User);
	await next(context);
});
```

- **The last part is needed.** `Services.AddOrleansIdentity()` from the `.Client` package only covers MVC controllers and SignalR hubs, not minimal
  API endpoints.
- The settings are in `Authentication:Schemes:Bearer`: `Authority` and `ValidAudiences` for an identity provider, or `ValidIssuer`, `ValidAudiences` and
  `SigningKeys` in development.
- Return 403 when the Silo refuses a call. It is a 500 otherwise:
  `new ExceptionHandlerOptions { StatusCodeSelector = ex => ex is UnauthorizedAccessException ? 403 : 500 }`.
- For development, let the AppHost make a random key on each run, pass it to the API and create a token for a user in each of two tenants. Add the
  tokens as secret parameters, so they are in the dashboard. Text the AppHost writes to the console may not show with `dotnet run`. Never put a key
  in a settings file, and refuse `SigningKeys` outside development.

### The web app (`src/Web`)

**This part wasn't tried.** Skip it when the app has no web pages. Until it is done, the web app can't call grains that need a user.

- `Helpdesk.Web` is an Orleans client as well, so the Silo trusts it. Sign users in with a cookie and an identity provider. `GetRDone.Web/Program.cs` in
  Continuum's `samples/GetRDone` shows that, with `AddOrleansIdentity()` from `ManagedCode.Orleans.Identity.Client` to pass the user on.
- A server page lives in a connection that lasts longer than a request. Check that a grain call from a click, not only from loading the page, arrives
  with the right user. Also check two users at the same time, and signing out.
- Browser pages call `/api` with the cookie, and the API expects a token. The forwarder in `Program.cs` has to add the user's token to the request.
- A cookie is sent by other sites' forms too, so protect `/api` against cross-site requests.

## 5. Change the Tickets domain

It is the worked example, so change it first, by the rules in sections 9 and 10. Slices then copy it.

The migration that adds the required `TenantId` column fails, or gives old rows an empty tenant, when the table has rows. Delete them in the
migration and give the column no default. Events without a tenant must be skipped by the projections.

## 6. Tests

- Every call needs a user. Sign one in before each test, such as with an xUnit `BeforeAfterTestAttribute`.
- **Memory streams pass on the publisher's user**, which hides an automation that forgot to sign in. Check `InitiatedBy` on the event it causes.
- Test through the real `Program.cs` of the Silo and the API as well, with `WebApplicationFactory`. A test cluster has its own registrations, so it
  doesn't notice when the Silo lacks one. Call `logging.ClearProviders()` in those hosts, or shutdown sometimes fails on Windows.

Don't finish before these pass, for both a command and each view:

| Case | Result |
|---|---|
| No token, or one that is expired or has the wrong key, issuer or audience | 401 |
| A token without a user or tenant, with two tenants, with `acme\|x` or `ACME` as tenant, or with `automation:x` as user | 403 |
| Another tenant's item | 404 |
| A list, its total and its pages | Only the user's own tenant |
| A tenant named in the body, query or headers | Ignored |
| A client's grain call into another tenant, without a user, or to a key without a tenant | `UnauthorizedAccessException`, and nothing is stored |
| A grain's call into another tenant | `UnauthorizedAccessException` |

Then set Tenancy and Identity to `on` in `.build-kit/CLAUDE.md`, and add the token to the `Invoke-RestMethod` examples in `README.md`:
`-Headers @{ Authorization = "Bearer $token" }`.
