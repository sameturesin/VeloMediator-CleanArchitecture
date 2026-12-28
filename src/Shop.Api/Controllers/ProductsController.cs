using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;
using VeloMediator;
using VeloMediator.AspNetCore;

namespace Shop.Api.Controllers;

/// <summary>A controller, to show that it works the same way. All other endpoints of the sample are minimal APIs.</summary>
[ApiController]
[Route("products")]
public sealed class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProductPage>> List(CancellationToken cancellationToken, int page = 1)
        => (await mediator.Send(new GetProducts(page), cancellationToken)).ToActionResult(r => Ok(r.Value));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetProduct(id), cancellationToken);
        if (result.Failure is null)
        {
            await mediator.Publish(new ProductViewed(id), cancellationToken); // returns at once, the counter is updated in the background
        }

        return result.ToActionResult(r => Ok(r.Value));
    }

    [HttpGet("my-prices")]
    public async Task<ActionResult<IReadOnlyDictionary<string, decimal>>> MyPrices(CancellationToken cancellationToken)
        => (await mediator.Send(new GetMyPrices(), cancellationToken)).ToActionResult(r => Ok(r.Value));

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateProduct command, CancellationToken cancellationToken)
        => (await mediator.Send(command, cancellationToken)).ToActionResult(r => CreatedAtAction(nameof(Get), new { id = r.Value }, r.Value));

    [HttpPut("{id:guid}/price")]
    public async Task<ActionResult> ChangePrice(Guid id, [FromBody] decimal price, CancellationToken cancellationToken)
        => (await mediator.Send(new ChangePrice(id, price), cancellationToken)).ToActionResult(_ => NoContent());
}
