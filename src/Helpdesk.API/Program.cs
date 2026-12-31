using System.Text.Json.Serialization;

using Helpdesk.API.Tickets;
using Helpdesk.SharedKernel;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddKeyedAzureTableServiceClient(HelpdeskStorage.ClusteringConnectionName);
builder.UseOrleansClient(client => client.AddActivityPropagation());

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
// Numbers must be JSON numbers. By default a string is accepted too, and the contract would say so.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    // The API's contract, at /openapi/v1.json.
    app.MapOpenApi();
}

app.MapTicketEndpoints();

app.Run();
