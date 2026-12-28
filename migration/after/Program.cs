using VeloMediator;
using Microsoft.Extensions.DependencyInjection;
using OldShop;

var services = new ServiceCollection();
services.AddSingleton<Stock>();
services.AddMediator(m => m
    .AddModule<OldShop.OldShopModule>()
    .AddBehavior(typeof(TraceBehavior<,>)));
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

Console.WriteLine($"Left: {await mediator.Send(new SellCommand("Keyboard", 2))}");
await mediator.Send(new RestockCommand("Keyboard", 5));
Console.WriteLine($"Left: {await mediator.Send(new StockQuery("Keyboard"))}");
await foreach (var name in mediator.Stream(new ProductNames()))
{
    Console.WriteLine(name);
}
