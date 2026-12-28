using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.AspNetCore;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Mailing;

/// <summary>
/// A small module needs no layers. Everything in it is internal: other projects can send it neither commands nor queries. They only see
/// the methods below.
/// </summary>
/// <remarks>
/// <see cref="FeatureBehavior{TRequest,TResponse}"/> has a constraint of its own, and the application cannot name the internal messages
/// that fulfill it. So the module prepares it. Without this line the build fails with VMED020.
/// </remarks>
[MediatorModule]
[ModuleBehavior(typeof(FeatureBehavior<,>))]
public sealed partial class MailingModule;

public static class Mailing
{
    /// <summary>The module has a database context of its own, with an outbox and an inbox in its own schema.</summary>
    public static IServiceCollection AddMailing(this IServiceCollection services, string connectionString) => services
        .AddDbContext<MailingDbContext>(o => o.UseNpgsql(connectionString, static npgsql => npgsql
            .EnableRetryOnFailure()
            .MigrationsHistoryTable("__EFMigrationsHistory", MailingDbContext.Schema)))
        .AddMediatorDatabase<MailingDbContext>(static o => o.ForProjectOf<MailingModule>())
        .AddSingleton<IMailServer, MailServerInLog>();

    public static IEndpointRouteBuilder MapMailing(this IEndpointRouteBuilder app)
    {
        var mails = app.MapGroup("/mails").WithTags("Mails");
        mails.MapGet("", static async (ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new GetSentMails(), cancellationToken)).ToHttpResult(static r => TypedResults.Ok(r.Value)));
        mails.MapPost("/{id:guid}/resend", static async (Guid id, ISender sender, CancellationToken cancellationToken)
            => (await sender.Send(new ResendMail(id), cancellationToken)).ToHttpResult(static _ => TypedResults.Accepted((string?)null)));
        return app;
    }
}
