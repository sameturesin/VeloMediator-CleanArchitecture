using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application;
using Shop.Application.Carts;
using Shop.Application.Operations;
using Shop.Application.Orders;
using Shop.Application.Products;
using Shop.Application.Reports;
using Shop.Domain;
using Shop.Infrastructure.Persistence;
using Shop.Mailing;
using VeloMediator;
using VeloMediator.Behaviors;
using VeloMediator.EntityFrameworkCore;
using VeloMediator.Testing;

namespace Shop.IntegrationTests;

public sealed class PostgreSqlTests(PostgreSqlShop server) : ShopTests(server), IClassFixture<PostgreSqlShop>;

public sealed class SqlServerTests(SqlServerShop server) : ShopTests(server), IClassFixture<SqlServerShop>;

/// <summary>The same tests for both databases. Nothing in them, and nothing in the application, asks which one it is.</summary>
public abstract class ShopTests(ShopServer server)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_order_is_paid_in_the_background_and_a_mail_is_sent_once()
    {
        using var ada = server.As("ada");
        var product = await server.NewProduct(10m, 5, Token);
        Assert.Equal(5, (await ada.Read<ProductDto>($"/products/{product}", Token)).Stock); // now it is in the cache

        var id = await ada.Buy(product, 2, "tok_ok", Token);

        Assert.Equal(20m, (await ada.OrderWhen(id, static o => o.Status == OrderStatus.Paid, Token)).Total);
        Assert.Equal(3, (await ada.Read<ProductDto>($"/products/{product}", Token)).Stock);
        Assert.Empty((await ada.Read<CartDto>("/cart", Token)).Items);
        await ShopClient.Until(() => MailsAbout(id), static mails => mails.Count == 1, Token);
        await ShopClient.Until(() => ada.Read<OrderDto[]>("/orders", Token), o => o.Single(o => o.Id == id).Status == OrderStatus.Paid, Token);

        // The inbox notes which handler has finished which message, in the database of that handler.
        await using var scope = server.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<MailingDbContext>().Set<InboxEntry>().AnyAsync(Token));
    }

    [Fact]
    public async Task The_same_key_orders_once()
    {
        using var ada = server.As("ada");
        var product = await server.NewProduct(10m, 5, Token);
        await ada.PostAsJsonAsync("/cart", new AddToCart(product, 1), Token);
        var key = Guid.NewGuid().ToString();

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ada.Order("tok_ok", key, Token)));

        Assert.All(answers, static a => Assert.Equal(HttpStatusCode.Created, a.StatusCode));
        Assert.Single((await Task.WhenAll(answers.Select(static a => a.Content.ReadFromJsonAsync<Guid>(Token)))).Distinct());
        Assert.Equal(4, (await ada.Read<ProductDto>($"/products/{product}", Token)).Stock);
        await ShouldFail(await ada.Order("tok_ok", key, Token, "Another address"), HttpStatusCode.Conflict, "idempotency.key-reused");
        await ShouldFail(await ada.Order("tok_ok", "", Token), HttpStatusCode.BadRequest, "idempotency.key-invalid");
    }

    [Fact]
    public async Task A_failure_takes_back_everything_that_the_handler_did()
    {
        using var ada = server.As("ada");
        var enough = await server.NewProduct(10m, 5, Token);
        var soldOut = await server.NewProduct(10m, 1, Token);
        await ada.PostAsJsonAsync("/cart", new AddToCart(enough, 2), Token);
        await ada.PostAsJsonAsync("/cart", new AddToCart(soldOut, 2), Token);

        var problem = await ShouldFail(await ada.Order("tok_ok", Guid.NewGuid().ToString(), Token), HttpStatusCode.Conflict, "product.sold-out");

        Assert.Equal("1 left, 2 in the cart.", Assert.Single(problem.GetProperty("errors").EnumerateObject()).Value[0].GetString());

        Assert.Equal(5, (await ada.Read<ProductDto>($"/products/{enough}", Token)).Stock);
        Assert.Equal(2, (await ada.Read<CartDto>("/cart", Token)).Items.Count);
        await using (var scope = server.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            Assert.True(await db.Set<AuditTableEntry>().AnyAsync(static e => e.UserId == "ada" && e.Outcome == AuditOutcome.Failed && e.Reason == "product.sold-out", Token));
        }

        Assert.Equal(HttpStatusCode.NoContent, (await ada.DeleteAsync(new Uri($"/cart/{enough}", UriKind.Relative), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ada.DeleteAsync(new Uri($"/cart/{soldOut}", UriKind.Relative), Token)).StatusCode);
    }

    [Fact]
    public async Task Two_customers_cannot_both_buy_the_last_piece()
    {
        using var ada = server.As("ada");
        using var grace = server.As("grace");
        var product = await server.NewProduct(10m, 1, Token);
        await ada.PostAsJsonAsync("/cart", new AddToCart(product, 1), Token);
        await grace.PostAsJsonAsync("/cart", new AddToCart(product, 1), Token);

        var answers = await Task.WhenAll(ada.Order("tok_ok", Guid.NewGuid().ToString(), Token), grace.Order("tok_ok", Guid.NewGuid().ToString(), Token));

        // Whoever comes second sees the new stock: the resilience behavior runs the handler again after the conflict.
        var second = answers.Single(static a => a.StatusCode != HttpStatusCode.Created);
        await ShouldFail(second, HttpStatusCode.Conflict, "product.sold-out");
        Assert.Equal(0, (await ada.Read<ProductDto>($"/products/{product}", Token)).Stock);
        using var loser = answers[0].StatusCode == HttpStatusCode.Conflict ? server.As("ada") : server.As("grace");
        await loser.DeleteAsync(new Uri($"/cart/{product}", UriKind.Relative), Token);
    }

    [Fact]
    public async Task A_declined_payment_cancels_the_order_and_puts_the_pieces_back()
    {
        using var ada = server.As("ada");
        var product = await server.NewProduct(10m, 5, Token);

        var id = await ada.Buy(product, 2, "tok_declined", Token);

        await ada.OrderWhen(id, static o => o.Status == OrderStatus.Cancelled, Token);
        await ShopClient.Until(() => ada.Read<ProductDto>($"/products/{product}", Token), static p => p.Stock == 5, Token);
        Assert.Contains("cancelled", (await ShopClient.Until(() => MailsAbout(id), static mails => mails.Count == 1, Token))[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_payment_is_tried_again_when_the_provider_does_not_answer()
    {
        using var ada = server.As("ada");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_unstable", Token);
        await ada.OrderWhen(id, static o => o.Status == OrderStatus.Paid, Token);
    }

    [Fact]
    public async Task A_message_that_fails_too_often_waits_for_a_person()
    {
        using var ada = server.As("ada");
        using var admin = server.As("admin");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_down", Token);

        var lost = await ShopClient.Until(() => admin.Read<UndeliveredMessage[]>("/undelivered-messages", Token), static m => m.Length == 1, Token);

        Assert.Equal(("shop.payment-due.v1", 3), (lost[0].Name, lost[0].Attempts));
        Assert.Equal("Degraded", await admin.GetStringAsync(new Uri("/health", UriKind.Relative), Token));
        Assert.Equal(OrderStatus.AwaitingPayment, (await ada.Read<OrderDto>($"/orders/{id}", Token)).Status);

        // Half an hour after an order that is not paid. The test does not wait for it.
        await server.Services.DeliverOutboxAsync(DateTimeOffset.UtcNow.AddMinutes(31), Token);
        await ShopClient.Until(() => MailsAbout(id), static mails => mails is [var mail] && mail.Contains("still waits", StringComparison.Ordinal), Token);

        // The customer gives up. The next delivery finds a cancelled order and succeeds.
        Assert.Equal(HttpStatusCode.NoContent, (await ada.DeleteAsync(new Uri($"/orders/{id}", UriKind.Relative), Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync(new Uri($"/undelivered-messages/{lost[0].Id}/retry", UriKind.Relative), null, Token)).StatusCode);
        await ShopClient.Until(() => admin.GetStringAsync(new Uri("/health", UriKind.Relative), Token), static h => h == "Healthy", Token);
    }

    [Fact]
    public async Task Permissions_are_checked_for_requests_and_streams()
    {
        using var nobody = server.CreateClient();
        using var ada = server.As("ada");
        foreach (var path in (string[])["/reports/2026-01-01", "/orders/export", "/mails"])
        {
            await ShouldFail(await nobody.GetAsync(new Uri(path, UriKind.Relative), Token), HttpStatusCode.Unauthorized, "unauthorized");
            await ShouldFail(await ada.GetAsync(new Uri(path, UriKind.Relative), Token), HttpStatusCode.Forbidden, "forbidden");
        }
    }

    [Fact]
    public async Task The_export_contains_all_orders_and_a_customer_only_sees_their_own()
    {
        using var ada = server.As("ada");
        using var grace = server.As("grace");
        using var admin = server.As("admin");
        var product = await server.NewProduct(10m, 5, Token);
        var first = await ada.Buy(product, 1, "tok_ok", Token);
        var second = await grace.Buy(product, 1, "tok_ok", Token);

        var exported = await admin.Read<ExportedOrder[]>("/orders/export", Token);

        Assert.Equal(10m, exported.Single(o => o.Id == first).Total);
        Assert.Equal(9m, exported.Single(o => o.Id == second).Total); // the wholesale price
        Assert.DoesNotContain(await ada.Read<OrderDto[]>("/orders", Token), o => o.Id == second);
        Assert.DoesNotContain(await grace.Read<OrderDto[]>("/orders", Token), o => o.Id == first);
        await ShouldFail(await ada.GetAsync(new Uri($"/orders/{second}", UriKind.Relative), Token), HttpStatusCode.NotFound, "order.unknown");
    }

    [Fact]
    public async Task A_new_price_replaces_the_cached_ones()
    {
        using var admin = server.As("admin");
        using var grace = server.As("grace");
        var product = await server.NewProduct(100m, 5, Token);
        var name = (await grace.Read<ProductDto>($"/products/{product}", Token)).Name;
        Assert.Equal(90m, (await grace.Read<Dictionary<string, decimal>>("/products/my-prices", Token))[name]);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/products/{product}/price", 200m, Token)).StatusCode);

        Assert.Equal(200m, (await grace.Read<ProductDto>($"/products/{product}", Token)).Price);
        Assert.Equal(180m, (await grace.Read<Dictionary<string, decimal>>("/products/my-prices", Token))[name]);
    }

    [Fact]
    public async Task Invalid_input_is_refused_with_all_problems()
    {
        using var admin = server.As("admin");
        var problem = await ShouldFail(await admin.PostAsJsonAsync("/products", new CreateProduct("", 0, -1), Token), HttpStatusCode.BadRequest, "validation");
        Assert.Equal(["Name", "Price", "Stock"], problem.GetProperty("errors").EnumerateObject().Select(static p => p.Name).Order());
        await ShouldFail(await admin.GetAsync(new Uri("/shipping?weight=0&express=false", UriKind.Relative), Token), HttpStatusCode.BadRequest, "shipping.weight");
    }

    [Fact]
    public async Task A_sales_report_is_written_by_two_handlers_in_parallel()
    {
        using var ada = server.As("ada");
        using var admin = server.As("admin");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_ok", Token);
        await ada.OrderWhen(id, static o => o.Status == OrderStatus.Paid, Token);
        var path = $"/reports/{DateTimeOffset.UtcNow:yyyy-MM-dd}";

        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync(new Uri(path, UriKind.Relative), null, Token)).StatusCode);

        await ShopClient.Until(async () => (await admin.GetAsync(new Uri(path, UriKind.Relative), Token)).StatusCode, static s => s == HttpStatusCode.OK, Token);
        Assert.True((await admin.Read<SalesReportDto>(path, Token)).Orders >= 1);
        server.Services.GetRequiredService<MessageRecorder>().ShouldHavePublished<SalesReportReady>();
    }

    [Fact]
    public async Task The_carrier_is_asked_again()
    {
        using var ada = server.As("ada");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_ok", Token);
        await ada.OrderWhen(id, static o => o.Status == OrderStatus.Paid, Token);
        Assert.Equal("On its way", await ada.Read<string>($"/orders/{id}/parcel", Token)); // the simulated carrier fails the first time
    }

    [Fact]
    public async Task A_product_view_is_counted_in_the_background()
    {
        using var ada = server.As("ada");
        var product = await server.NewProduct(10m, 5, Token);
        await ada.Read<ProductDto>($"/products/{product}", Token);
        await ada.Read<ProductDto>($"/products/{product}", Token);
        await ShopClient.Until(() => Count(product), static c => c == 2, Token);

        async Task<long> Count(Guid id)
        {
            await using var scope = server.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ShopDbContext>().ProductViews.Where(v => v.ProductId == id).Select(static v => v.Count).SingleOrDefaultAsync(Token);
        }
    }

    /// <summary>The worker runs it by its schedule. An administration page could start it like this.</summary>
    [Fact]
    public async Task A_recurring_command_can_be_started_now()
    {
        await using var scope = server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        var before = DateTimeOffset.UtcNow.AddSeconds(-1); // the clock of the database may differ a little

        await ShopClient.Until(() => db.RunRecurringCommandNowAsync("shop.cancel-unpaid-orders", Token), static found => found, Token);

        await ShopClient.Until(
            () => db.Set<RecurringCommandEntry>().AsNoTracking().SingleAsync(Token),
            c => c.SucceededAt >= before,
            Token);
    }

    [Fact]
    public async Task The_history_of_an_order_is_written_with_each_change()
    {
        using var ada = server.As("ada");
        using var grace = server.As("grace");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_ok", Token);
        await ada.OrderWhen(id, static o => o.Status == OrderStatus.Paid, Token);

        Assert.Equal(["OrderPlaced", "OrderPaid"], (await ada.Read<OrderHistoryLine[]>($"/orders/{id}/history", Token)).Select(static l => l.What));
        await ShouldFail(await grace.GetAsync(new Uri($"/orders/{id}/history", UriKind.Relative), Token), HttpStatusCode.NotFound, "order.unknown");
    }

    /// <summary>The model gets no more rights than the user who talks to it.</summary>
    [Fact]
    public async Task The_assistant_only_sees_the_orders_of_the_user()
    {
        using var nobody = server.CreateClient();
        using var grace = server.As("grace");
        await grace.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_ok", Token);
        var orders = await ShopClient.Until(() => grace.Read<OrderDto[]>("/orders", Token), static o => o.All(static o => o.Status != OrderStatus.AwaitingPayment), Token);

        Assert.Equal($"You have {orders.Length} orders.", await Ask(grace));
        Assert.Equal("I may not look at your orders.", await Ask(nobody));

        static async Task<string?> Ask(HttpClient client)
        {
            var response = await client.PostAsJsonAsync("/assistant", new { text = "How many orders do I have?" }, Token);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<string>(Token);
        }
    }

    /// <summary>For programs that know their messages only at run time.</summary>
    [Fact]
    public async Task A_message_can_be_sent_as_an_object()
    {
        await using var scope = server.Services.CreateAsyncScope();
        object message = new CancelUnpaidOrders(TimeSpan.FromDays(1));
        var response = await scope.ServiceProvider.GetRequiredService<ISender>().Send(message, Token);
        Assert.Null(Assert.IsAssignableFrom<IHasFailure>(response).Failure);
    }

    [Fact]
    public async Task A_mail_can_be_sent_again_unless_the_feature_is_off()
    {
        using var ada = server.As("ada");
        using var admin = server.As("admin");
        var id = await ada.Buy(await server.NewProduct(10m, 5, Token), 1, "tok_ok", Token);
        await ShopClient.Until(() => MailsAbout(id), static mails => mails.Count == 1, Token);
        var mail = (await admin.Read<JsonElement>("/mails", Token)).EnumerateArray().First().GetProperty("id").GetGuid();
        var path = new Uri($"/mails/{mail}/resend", UriKind.Relative);

        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync(path, null, Token)).StatusCode);
        await ShouldFail(await admin.PostAsync(path, null, Token), HttpStatusCode.Conflict, "too-soon");

        await using var without = server.WithWebHostBuilder(static b => b.UseSetting("Features:resend-mail", "false"));
        using var client = without.CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-User", "admin");
        await ShouldFail(await client.PostAsync(path, null, Token), HttpStatusCode.ServiceUnavailable, "feature.off");
    }

    [Fact]
    public async Task Many_customers_can_buy_the_same_product_at_the_same_time()
    {
        var product = await server.NewProduct(10m, 100, Token);
        string[] users = ["ada", "grace", "admin"];
        foreach (var user in users)
        {
            using var client = server.As(user);
            await client.PostAsJsonAsync("/cart", new AddToCart(product, 1), Token);
        }

        var answers = await Task.WhenAll(users.Select(async user =>
        {
            using var client = server.As(user);
            return (await client.Order("tok_ok", Guid.NewGuid().ToString(), Token)).StatusCode;
        }));

        Assert.All(answers, static status => Assert.Equal(HttpStatusCode.Created, status));
        using var ada = server.As("ada");
        Assert.Equal(97, (await ada.Read<ProductDto>($"/products/{product}", Token)).Stock);
    }

    [Fact]
    public async Task An_unknown_product_in_the_body_is_answered_with_422()
    {
        using var ada = server.As("ada");
        await ShouldFail(await ada.PostAsJsonAsync("/cart", new AddToCart(Guid.NewGuid(), 1), Token), HttpStatusCode.UnprocessableEntity, "product.unknown");
    }

    /// <summary>The helpers send a message without HTTP, through the same pipeline and in a scope of its own.</summary>
    [Fact]
    public async Task Messages_can_be_sent_without_a_web_request()
    {
        var product = await server.NewProduct(10m, 5, Token);

        Assert.Equal(product, (await server.Services.SendInScope(new GetProduct(product), Token)).Value!.Id);
        await server.Services.PublishInScope(new ShopStarted(), Token);
        // Nobody is signed in here, so the behavior for streams refuses.
        var refused = await Assert.ThrowsAsync<RequestFailedException>(() => server.Services.StreamInScope(new ExportOrders(), Token));

        Assert.Equal(FailureKind.Unauthorized, refused.Failure.Kind);
        Assert.NotEmpty(server.Services.GetRequiredService<MessageRecorder>().Published<ShopStarted>());
    }

    private async Task<List<string>> MailsAbout(Guid order)
    {
        await using var scope = server.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MailingDbContext>().Mails.Where(m => m.Subject.Contains(order.ToString())).Select(static m => m.Subject).ToListAsync(Token);
    }

    private static async Task<JsonElement> ShouldFail(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(code, problem.GetProperty("code").GetString());
        return problem;
    }
}
