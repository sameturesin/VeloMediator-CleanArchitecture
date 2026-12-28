using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Controllers;
using Shop.Api.Setup;
using Shop.Application.Products;
using Shop.SharedKernel;
using VeloMediator;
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
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_behavior_is_tested_with_a_stand_in_for_the_rest_of_the_pipeline(bool isOn)
    {
        var handled = false;
        var next = RequestPipeline<Beta, Result<int>>.From(
            (_, _) =>
            {
                handled = true;
                return new(42);
            },
            failure => failure);

        var result = await new FeatureBehavior<Beta, Result<int>>(new Switches(isOn)).Handle(new Beta(), next, Token);

        Assert.Equal(isOn, handled);
        Assert.Equal(isOn ? null : "feature.off", result.Failure?.Code);
    }

    [Fact]
    public async Task A_stream_ends_when_its_time_is_over()
    {
        var next = StreamPipeline<Endless, int>.From(static (_, token) => Numbers(token));
        var received = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in new StreamTimeLimitBehavior<Endless, int>().Handle(new Endless(), next, Token))
            {
                received++;
            }
        });

        Assert.True(received > 0);
        Assert.False(Token.IsCancellationRequested);
    }

    private static async IAsyncEnumerable<int> Numbers([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 0; ; i++)
        {
            yield return i;
            await Task.Delay(20, cancellationToken);
        }
    }

    private sealed class Switches(bool isOn) : IFeatureSwitches
    {
        public bool IsOn(string feature) => isOn;
    }
}

public sealed record Beta : IShopQuery<int>, IFeatureRequest
{
    public string Feature => "beta";
}

[Resilience(TimeoutSeconds = 1)]
public sealed record Endless : IStreamQuery<int>;
