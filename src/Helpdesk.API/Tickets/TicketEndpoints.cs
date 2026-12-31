using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.API.Tickets;

/// <summary>
///     The tickets' endpoints. Each calls one grain method and returns its result; a failed result becomes a problem details
///     response. The rules stay in the grains. Declare the error statuses an endpoint returns, since OpenAPI can't tell them
///     from the code.
/// </summary>
/// <remarks>The starter has no sign-in, so anyone who can reach these endpoints can call them. Add authorization before you publish them.</remarks>
public static class TicketEndpoints
{
    public static IEndpointRouteBuilder MapTicketEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var tickets = endpoints.MapGroup("/tickets").WithTags("Tickets");

        tickets.MapPost("/", (OpenTicketRequest request, IGrainFactory grains) =>
            {
                var ticketId = TicketId.Format(Guid.CreateVersion7());
                return grains.GetGrain<ITicketGrain>(ticketId)
                    .OpenTicketAsync(new OpenTicketCommand(request.Title, request.CustomerEmail, request.Priority))
                    .Map(response => new OpenTicketResult(ticketId, response.Version))
                    .ToCreatedHttpResult(opened => $"/tickets/{opened.TicketId}");
            })
            .WithName("OpenTicket")
            .WithSummary("Opens a ticket.")
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        tickets.MapGet("/", (IGrainFactory grains, int skip = 0, int take = 50) =>
                grains.GetGrain<IOpenTicketsGrain>(IOpenTicketsGrain.Key)
                    .GetTicketsAsync(skip, take)
                    .ToOkHttpResult())
            .WithName("GetOpenTickets")
            .WithSummary("A page of the tickets that are not closed, oldest first.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        tickets.MapGet("/{ticketId:guid}", (Guid ticketId, IGrainFactory grains) =>
                grains.GetGrain<ITicketDetailsGrain>(TicketId.Format(ticketId))
                    .GetDetailsAsync()
                    .ToOkHttpResult())
            .WithName("GetTicketDetails")
            .WithSummary("Everything about one ticket.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}

public sealed record OpenTicketRequest(string Title, string CustomerEmail, string Priority);

/// <param name="Version">How many events the ticket has. The read models show the ticket shortly after.</param>
public sealed record OpenTicketResult(string TicketId, int Version);
