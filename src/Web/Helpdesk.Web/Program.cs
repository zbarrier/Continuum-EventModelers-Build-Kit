using Helpdesk.SharedKernel;
using Helpdesk.Web.Components;

using MudBlazor.Services;

using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddKeyedAzureTableServiceClient(HelpdeskStorage.ClusteringConnectionName);
builder.UseOrleansClient(client => client.AddActivityPropagation());

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddMudServices();
builder.Services.AddHttpForwarderWithServiceDiscovery();

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Helpdesk.Web.Client._Imports).Assembly);

// The browser pages call the API through this app, so they need no CORS and a sign-in cookie reaches it.
// "api" is the API's name in the AppHost.
app.MapForwarder("/api/{**path}", "https+http://api", transforms => transforms.AddPathRemovePrefix("/api"));

app.Run();
