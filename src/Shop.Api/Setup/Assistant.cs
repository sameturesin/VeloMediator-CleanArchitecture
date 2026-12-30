using System.Text.Json;
using Microsoft.Extensions.AI;
using Shop.SharedKernel;
using VeloMediator.AI;

namespace Shop.Api.Setup;

internal static class AssistantServices
{
    /// <summary>
    /// A model may call the queries with <c>[AITool]</c>, and nothing else. Each call is an ordinary query of the user who asks: with the
    /// permission check, the cache and the log.
    /// </summary>
    public static void AddAssistant(this IServiceCollection services)
    {
        services.AddMediatorTools(static o => o.SelectResponse = static response => response is IHasValue result ? result.Value : response);
        services.AddChatClient(new SimulatedModel()).UseFunctionInvocation();
    }
}

/// <summary>
/// Stands for a real model, so that the sample runs without an account. Whatever you ask, it looks at your orders and counts them. Replace
/// it with any other <see cref="IChatClient"/>.
/// </summary>
internal sealed class SimulatedModel : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var answer = messages.SelectMany(static m => m.Contents).OfType<FunctionResultContent>().LastOrDefault();
        return Task.FromResult(new ChatResponse(answer switch
        {
            null => new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("1", "GetMyOrders")]),
            { Result: JsonElement { ValueKind: JsonValueKind.Array } orders } => new ChatMessage(ChatRole.Assistant, $"You have {orders.GetArrayLength()} orders."),
            _ => new ChatMessage(ChatRole.Assistant, "I may not look at your orders."),
        }));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
