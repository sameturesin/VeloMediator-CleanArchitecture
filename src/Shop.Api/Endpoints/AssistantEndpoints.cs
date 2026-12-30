using Microsoft.Extensions.AI;
using VeloMediator.AI;

namespace Shop.Api.Endpoints;

public sealed record Question(string Text);

internal static class AssistantEndpoints
{
    public static void MapAssistant(this IEndpointRouteBuilder app)
        => app.MapPost("/assistant", static async (Question question, IChatClient model, IServiceProvider services, CancellationToken cancellationToken) =>
        {
            var options = new ChatOptions { Tools = [.. services.GetMediatorTools()] };
            return TypedResults.Ok((await model.GetResponseAsync(question.Text, options, cancellationToken)).Text);
        }).WithTags("Assistant");
}
