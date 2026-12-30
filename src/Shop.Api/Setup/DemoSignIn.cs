using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator.AspNetCore;

namespace Shop.Api.Setup;

/// <summary>
/// NOT A REAL SIGN-IN. It believes the header <c>X-Demo-User</c>, so that you can try the sample without an identity provider. It refuses
/// to start outside of the Development environment. Replace it, for example with <c>AddJwtBearer</c>. The mediator only sees the claims.
/// </summary>
internal sealed class DemoSignIn(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Header = "X-Demo-User";

    private static readonly Dictionary<string, (string? Group, string[] Permissions)> Users = new()
    {
        ["ada"] = (null, [Permissions.Shop]),
        ["grace"] = (Pricing.Wholesale, [Permissions.Shop]),
        ["admin"] = (null, [Permissions.Shop, Permissions.ManageProducts, Permissions.ExportOrders, Permissions.ReadReports, Permissions.Operate]),
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var name = Request.Headers[Header].ToString();
        if (!Users.TryGetValue(name, out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(Scheme.Name);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, name));
        identity.AddClaims(user.Permissions.Select(static p => new Claim("permission", p)));
        if (user.Group is not null)
        {
            identity.AddClaim(new Claim("group", user.Group));
        }

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

internal static class SignInServices
{
    public static void AddDemoSignIn(this IServiceCollection services, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("The demo sign-in believes everybody. Register a real authentication before you leave the Development environment.");
        }

        services.AddAuthentication("Demo").AddScheme<AuthenticationSchemeOptions, DemoSignIn>("Demo", null);

        // Who sends a request? The audit, the cache, idempotency and the handlers ask IRequestUser. The outbox stores the answer with each
        // message, so its handlers know who caused it.
        services.AddHttpRequestUser(static o => o.GroupIdClaim = "group");
        services.AddClaimPermissions(); // [RequirePermission("shop")] needs the claim "permission" with the value "shop"
    }
}
