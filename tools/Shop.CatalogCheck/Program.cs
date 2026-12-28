using Microsoft.Extensions.DependencyInjection;
using Shop.CatalogCheck;
using VeloMediator;

// Checks a file with products before somebody imports it: name;price;stock
var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "products.csv");
var services = new ServiceCollection();
services.AddSingleton<RequestCounter>();
services.AddMediator(static m => m
    .AddModule<CatalogCheckModule>()
    .AddBehavior(typeof(CountRequests<,>), ServiceLifetime.Singleton)
    .AddBehavior(typeof(FileErrors<,>), ServiceLifetime.Singleton));
await using var provider = services.BuildServiceProvider(validateScopes: true);
await using var scope = provider.CreateAsyncScope();
var sender = scope.ServiceProvider.GetRequiredService<ISender>();

try
{
    Console.WriteLine($"File {await sender.Send(new Fingerprint(path))}");
}
catch (RequestFailedException e)
{
    Console.Error.WriteLine($"{e.Failure.Code}: {e.Failure.Message}");
    return 2;
}

var (lines, problems) = (0, 0);
await foreach (var line in sender.Stream(new ReadLines(path)))
{
    lines++;
    var problem = await sender.Send(new CheckLine(line.Text));
    if (problem != LineProblem.None)
    {
        problems++;
        Console.WriteLine($"Line {line.Number}: {problem}");
    }
}

Console.WriteLine($"{lines} lines, {problems} problems, {provider.GetRequiredService<RequestCounter>().Count} requests");
return problems == 0 ? 0 : 1;
