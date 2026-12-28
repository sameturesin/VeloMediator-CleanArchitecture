using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;

namespace Shop.Application.Reports;

/// <summary>Answers at once. The report is written afterwards.</summary>
[RequirePermission(Permissions.ReadReports)]
public sealed partial record RequestSalesReport(DateOnly Day) : IShopCommand<Unit>;

internal sealed class RequestSalesReportHandler(IOutbox outbox) : IRequestHandler<RequestSalesReport, Result<Unit>>
{
    public ValueTask<Result<Unit>> Handle(RequestSalesReport request, CancellationToken cancellationToken)
    {
        outbox.Add(new SalesReportDue(request.Day)); // no entity is involved, so the handler stores the message itself
        return new(Unit.Value);
    }
}

[MessageName("shop.sales-report-due.v1")]
public sealed record SalesReportDue(DateOnly Day) : IOutboxMessage;

/// <summary>
/// Parallel: the handlers have nothing to do with each other. Each gets a scope and so a <c>DbContext</c> of its own. If one fails, the
/// others still run, and the publisher gets the exception.
/// </summary>
[NotificationStrategy(PublishStrategy.Parallel)]
public sealed record SalesReportReady(DateOnly Day, int Orders, decimal Revenue) : INotification;

internal sealed class WriteSalesReport(IShopDb db, IPublisher publisher) : INotificationHandler<SalesReportDue>
{
    public async ValueTask Handle(SalesReportDue notification, CancellationToken cancellationToken)
    {
        var start = new DateTimeOffset(notification.Day, TimeOnly.MinValue, TimeSpan.Zero);
        var end = start.AddDays(1);
        var totals = await db.Orders.Where(o => o.PaidAt >= start && o.PaidAt < end).Select(static o => o.Total).ToListAsync(cancellationToken);
        await publisher.Publish(new SalesReportReady(notification.Day, totals.Count, totals.Sum()), cancellationToken);
    }
}

/// <summary>May run twice, because the outbox delivers at least once. The second time writes the same row again.</summary>
internal sealed class ArchiveSalesReport(IShopDb db) : INotificationHandler<SalesReportReady>
{
    public async ValueTask Handle(SalesReportReady notification, CancellationToken cancellationToken)
    {
        var report = await db.SalesReports.SingleOrDefaultAsync(r => r.Day == notification.Day, cancellationToken);
        if (report is null)
        {
            report = new SalesReport(notification.Day);
            db.SalesReports.Add(report);
        }

        report.Update(notification.Orders, notification.Revenue);
        await db.SaveChangesAsync(cancellationToken); // a scope of its own, so nobody else saves
    }
}

internal sealed class PostSalesReport(ITeamChat chat) : INotificationHandler<SalesReportReady>
{
    public ValueTask Handle(SalesReportReady notification, CancellationToken cancellationToken)
        => chat.Post(string.Create(CultureInfo.InvariantCulture, $"{notification.Day:yyyy-MM-dd}: {notification.Orders} orders, {notification.Revenue:0.00}"), cancellationToken);
}

public sealed record SalesReportDto(DateOnly Day, int Orders, decimal Revenue);

[RequirePermission(Permissions.ReadReports)]
public sealed partial record GetSalesReport(DateOnly Day) : IShopQuery<SalesReportDto>;

internal sealed class GetSalesReportHandler(IShopDb db) : IRequestHandler<GetSalesReport, Result<SalesReportDto>>
{
    public async ValueTask<Result<SalesReportDto>> Handle(GetSalesReport request, CancellationToken cancellationToken)
    {
        var report = await db.SalesReports.AsNoTracking().Where(r => r.Day == request.Day)
            .Select(static r => new SalesReportDto(r.Day, r.Orders, r.Revenue)).SingleOrDefaultAsync(cancellationToken);
        return report is null ? new Failure(FailureKind.NotFound, "report.missing", "There is no report for this day yet.") : report;
    }
}
