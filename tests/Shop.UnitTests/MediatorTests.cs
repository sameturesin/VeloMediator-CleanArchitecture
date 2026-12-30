using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.Api.Controllers;
using Shop.Api.Setup;
using Shop.Application.Operations;
using Shop.Application.Orders;
using Shop.Application.Products;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator;
using VeloMediator.Behaviors;
using VeloMediator.Testing;

namespace Shop.UnitTests;

public sealed class MediatorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_handler_is_a_plain_class()
        => Assert.Equal(new ShippingCost(15m), await new CalculateShippingHandler().Handle(new CalculateShipping(1.2m, Express: true), Token));

    [Fact]
    public async Task A_controller_works_with_a_fake_mediator()
    {
        var product = new ProductDto(Guid.NewGuid(), "Keyboard", 40m, 2);
        var mediator = new FakeMediator().Setup((GetProduct _) => (Result<ProductDto>)product);

        var response = await new ProductsController(mediator).Get(product.Id, Token);

        Assert.Equal(product, Assert.IsType<OkObjectResult>(response.Result).Value);
        mediator.ShouldHaveSent<GetProduct>(q => q.Id == product.Id);
        mediator.ShouldHavePublished<ProductViewed>(v => v.ProductId == product.Id);
    }

    [Fact]
    public async Task An_unknown_product_is_not_counted_as_viewed()
    {
        var mediator = new FakeMediator().Setup((GetProduct _) => (Result<ProductDto>)new Failure(FailureKind.NotFound, "product.unknown", "Unknown"));

        var response = await new ProductsController(mediator).Get(Guid.NewGuid(), Token);

        Assert.Equal(404, Assert.IsAssignableFrom<ObjectResult>(response.Result).StatusCode);
        mediator.ShouldNotHavePublished<ProductViewed>();
        mediator.ShouldNotHaveSent<GetProducts>();
        Assert.Throws<MessageAssertionException>(() => mediator.ShouldHavePublished<ProductViewed>()); // the message lists what was sent instead
    }

    [Fact]
    public async Task A_fake_stream_returns_prepared_items()
    {
        ExportedOrder[] orders = [new(Guid.NewGuid(), "ada", OrderStatus.Paid, 10m), new(Guid.NewGuid(), "grace", OrderStatus.Cancelled, 9m)];
        var mediator = new FakeMediator().SetupStream((ExportOrders _) => orders);

        Assert.Equal(orders, await mediator.Stream(new ExportOrders(), Token).ToListAsync(Token));
    }

    [Fact]
    public async Task A_behavior_for_notifications_passes_them_on()
    {
        var handled = 0;
        var next = NotificationPipeline<ShopStarted>.From((_, _) =>
        {
            handled++;
            return default;
        });

        await new NotificationLogBehavior<ShopStarted>(NullLogger<NotificationLog>.Instance).Handle(new ShopStarted(), next, Token);

        Assert.Equal(1, handled);
    }

    [Fact]
    public async Task A_behavior_is_tested_with_a_stand_in_for_the_rest_of_the_pipeline()
    {
        var handled = 0;
        var next = RequestPipeline<Ring, Result<int>>.From(
            (_, _) =>
            {
                handled++;
                return new(42);
            },
            failure => failure);
        var clock = new Clock();
        var behavior = new ThrottleBehavior<Ring, Result<int>>(new Throttle(clock));

        Assert.Equal(42, (await behavior.Handle(new Ring("front"), next, Token)).Value);
        Assert.Equal("too-soon", (await behavior.Handle(new Ring("front"), next, Token)).Failure?.Code);
        Assert.Equal(42, (await behavior.Handle(new Ring("back"), next, Token)).Value);
        clock.Now += TimeSpan.FromMinutes(1);
        Assert.Equal(42, (await behavior.Handle(new Ring("front"), next, Token)).Value);
        Assert.Equal(3, handled);
    }

    [Fact]
    public async Task A_service_that_keeps_failing_is_not_asked_any_more()
    {
        var asked = 0;
        var next = RequestPipeline<TrackOrder, Result<string>>.From(
            (_, _) =>
            {
                asked++;
                throw new HttpRequestException("The carrier does not answer.");
            },
            failure => failure);
        var behavior = new CircuitBreakerBehavior<TrackOrder, Result<string>>(Options.Create(new RequestCircuitBreakerOptions { MinimumThroughput = 2 }), NullLogger<CircuitBreakerLog>.Instance);
        var request = new TrackOrder(Guid.NewGuid());
        await Assert.ThrowsAsync<HttpRequestException>(async () => await behavior.Handle(request, next, Token));
        await Assert.ThrowsAsync<HttpRequestException>(async () => await behavior.Handle(request, next, Token));

        Assert.Equal("circuit.open", (await behavior.Handle(request, next, Token)).Failure?.Code);
        Assert.Equal(2, asked);
    }

    /// <summary>The time limit is for each item. A reader may take as long as it wants, but a handler that hangs is stopped.</summary>
    [Fact]
    public async Task A_stream_that_hangs_is_stopped()
    {
        var next = StreamPipeline<Hanging, int>.From(static (_, token) => Numbers(token));
        var received = 0;

        var exception = await Assert.ThrowsAsync<RequestFailedException>(async () =>
        {
            await foreach (var _ in new StreamTimeoutBehavior<Hanging, int>(Options.Create(new RequestResilienceOptions())).Handle(new Hanging(), next, Token))
            {
                received++;
            }
        });

        Assert.Equal((3, "timeout"), (received, exception.Failure.Code));
        Assert.False(Token.IsCancellationRequested);
    }

    private static async IAsyncEnumerable<int> Numbers([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 0; i < 3; i++)
        {
            yield return i;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

public sealed record Ring(string Door) : IShopQuery<int>, IThrottled
{
    public string ThrottleKey => Door;
}

[Resilience(TimeoutSeconds = 1)]
public sealed record Hanging : IStreamQuery<int>;
