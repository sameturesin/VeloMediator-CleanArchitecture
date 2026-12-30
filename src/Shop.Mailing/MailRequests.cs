using Microsoft.EntityFrameworkCore;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Mailing;

internal sealed record MailDto(Guid Id, string Recipient, string Subject, DateTimeOffset SentAt);

[RequirePermission(Permissions.Operate)]
internal sealed partial record GetSentMails : IShopQuery<IReadOnlyList<MailDto>>;

internal sealed class GetSentMailsHandler(MailingDbContext db) : IRequestHandler<GetSentMails, Result<IReadOnlyList<MailDto>>>
{
    public async ValueTask<Result<IReadOnlyList<MailDto>>> Handle(GetSentMails request, CancellationToken cancellationToken)
        => await db.Mails.AsNoTracking().OrderByDescending(static m => m.SentAt).Take(100)
            .Select(static m => new MailDto(m.Id, m.Recipient, m.Subject, m.SentAt)).ToListAsync(cancellationToken);
}

/// <summary>Can be switched off with <c>Features:resend-mail</c>, and works once a minute for each mail.</summary>
[RequirePermission(Permissions.Operate)]
[RequireFeature("resend-mail")]
internal sealed partial record ResendMail(Guid Id) : IShopCommand<Unit>, IThrottled
{
    public string ThrottleKey => $"{Id}";
}

internal sealed class ResendMailHandler(MailingDbContext db) : IRequestHandler<ResendMail, Result<Unit>>
{
    public async ValueTask<Result<Unit>> Handle(ResendMail request, CancellationToken cancellationToken)
    {
        if (!await db.Mails.AnyAsync(m => m.Id == request.Id, cancellationToken))
        {
            return new Failure(FailureKind.NotFound, "mail.unknown", "There is no such mail.");
        }

        db.AddToOutbox(new MailDueAgain(request.Id)); // the outbox of this module
        return Unit.Value;
    }
}

[MessageName("mailing.mail-due-again.v1")]
internal sealed record MailDueAgain(Guid MailId) : IOutboxMessage;

internal sealed class SendMailAgain(MailingDbContext db, IMailServer server) : INotificationHandler<MailDueAgain>
{
    public async ValueTask Handle(MailDueAgain notification, CancellationToken cancellationToken)
    {
        var mail = await db.Mails.AsNoTracking().SingleAsync(m => m.Id == notification.MailId, cancellationToken);
        await server.Send(mail.Recipient, mail.Subject, cancellationToken);
    }
}
