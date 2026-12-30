using Shop.Application.Operations;
using Shop.Application.Reports;
using VeloMediator;
using VeloMediator.AspNetCore;

namespace Shop.Api.Endpoints;

internal static class OperationEndpoints
{
    public static void MapReports(this IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/reports").WithTags("Reports");

        reports.MapPost("/{day}", static async (DateOnly day, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new RequestSalesReport(day), cancellationToken)).ToHttpResult(_ => TypedResults.Accepted($"/reports/{day:yyyy-MM-dd}")));

        reports.MapGet("/{day}", static async (DateOnly day, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetSalesReport(day), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));
    }

    public static void MapOperations(this IEndpointRouteBuilder app)
    {
        var messages = app.MapGroup("/undelivered-messages").WithTags("Operations");

        messages.MapGet("", static async (ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetUndeliveredMessages(), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        messages.MapPost("/retry", static async (ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new RetryAllMessages(), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));

        messages.MapPost("/{id:guid}/retry", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new RetryMessage(id), cancellationToken)).ToHttpResult(static _ => TypedResults.Accepted((string?)null)));
    }
}
