using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Carts;
using Shop.Application.Orders;
using Shop.Application.Products;
using VeloMediator;

namespace Shop.Application;

/// <summary>The generator writes the other half: one typed registration for each handler of this project.</summary>
[MediatorModule]
public sealed partial class ShopModule;

public static class ShopValidators
{
    public static IServiceCollection AddShopValidators(this IServiceCollection services) => services
        .AddScoped<IValidator<CreateProduct>, CreateProductValidator>()
        .AddScoped<IValidator<ChangePrice>, ChangePriceValidator>()
        .AddScoped<IValidator<AddToCart>, AddToCartValidator>()
        .AddScoped<IValidator<PlaceOrder>, PlaceOrderValidator>();
}
