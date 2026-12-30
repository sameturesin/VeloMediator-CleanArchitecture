using Shop.Application.Orders;
using VeloMediator.EntityFrameworkCore;

namespace Shop.Api.Setup;

internal static class JobServices
{
    /// <summary>
    /// With several servers, one of them runs it. The command goes through all behaviors, like one from a web request, and the end of the
    /// run is noted in its transaction.
    /// </summary>
    public static void AddScheduledJobs(this IServiceCollection services, IConfiguration configuration)
    {
        var schedule = configuration["Jobs:CancelUnpaidOrders:Schedule"] ?? "*/5 * * * *";
        var olderThan = configuration.GetValue("Jobs:CancelUnpaidOrders:OlderThan", TimeSpan.FromHours(2));
        services.AddRecurringCommand("shop.cancel-unpaid-orders", schedule, _ => new CancelUnpaidOrders(olderThan));
    }
}
