using MediatR;
using Microsoft.Extensions.DependencyInjection;
using OldShop;

var services = new ServiceCollection();
services.AddSingleton<Stock>();
services.AddMediatR(c =>
{
    c.RegisterServicesFromAssembly(typeof(SellCommand).Assembly);
    c.AddOpenBehavior(typeof(TraceBehavior<,>));
});
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

Console.WriteLine($"Left: {await mediator.Send(new SellCommand("Keyboard", 2))}");
await mediator.Send(new RestockCommand("Keyboard", 5));
Console.WriteLine($"Left: {await mediator.Send(new StockQuery("Keyboard"))}");
await foreach (var name in mediator.CreateStream(new ProductNames()))
{
    Console.WriteLine(name);
}
