using System.Reflection;
using Shop.Application;
using Shop.Contracts;
using Shop.Domain;
using Shop.Infrastructure.Persistence;
using Shop.Mailing;
using Shop.SharedKernel;

namespace Shop.UnitTests;

/// <summary>Dependencies point inwards. The project files say so, and these tests notice when somebody adds a reference.</summary>
public sealed class ArchitectureTests
{
    [Fact]
    public void The_domain_only_knows_the_interfaces_of_the_mediator()
        => Assert.Equal(["VeloMediator.Abstractions"], References(typeof(Order).Assembly));

    [Fact]
    public void The_contracts_only_know_the_interfaces_of_the_mediator()
        => Assert.Equal(["VeloMediator.Abstractions"], References(typeof(OrderPaidMessage).Assembly));

    [Fact]
    public void The_shared_kernel_only_knows_the_interfaces_of_the_mediator()
        => Assert.Equal(["VeloMediator.Abstractions"], References(typeof(IFeatureRequest).Assembly));

    [Fact]
    public void The_application_knows_neither_the_infrastructure_nor_the_database_product()
    {
        var references = References(typeof(ShopModule).Assembly);
        Assert.DoesNotContain(references, static r => r is "Shop.Infrastructure" or "Shop.Api" or "Shop.Mailing" || r.StartsWith("Npgsql", StringComparison.Ordinal)
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || r == "VeloMediator.EntityFrameworkCore");
    }

    [Fact]
    public void Only_the_database_projects_know_a_database_product()
    {
        foreach (var assembly in (Assembly[])[typeof(ShopDbContext).Assembly, typeof(MailingModule).Assembly])
        {
            Assert.DoesNotContain(References(assembly), static r => r.Contains("Npgsql", StringComparison.Ordinal) || r.Contains("SqlServer", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void The_mailing_module_only_knows_the_contracts_of_the_shop()
        => Assert.Equal(["Shop.Contracts", "Shop.SharedKernel"], References(typeof(MailingModule).Assembly).Where(static r => r.StartsWith("Shop.", StringComparison.Ordinal)));

    private static string[] References(Assembly assembly)
        => [.. assembly.GetReferencedAssemblies().Select(static a => a.Name!).Where(static n => !n.StartsWith("System.", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
}
