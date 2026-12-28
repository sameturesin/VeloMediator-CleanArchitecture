using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Shop.Domain;
using Shop.SharedKernel;
using VeloMediator.Behaviors;

namespace Shop.Api.Setup;

/// <summary>
/// NOT A REAL SIGN-IN. It believes the header <c>X-Demo-User</c>, so that you can try the sample without an identity provider. It refuses
/// to start outside of the Development environment. Replace it, for example with <c>AddJwtBearer</c>. The mediator only sees the two
/// classes below it.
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

/// <summary>Who sends a request? The audit, the cache, idempotency and the handlers ask this class. Outside of a web request it is nobody.</summary>
internal sealed class HttpUser(IHttpContextAccessor accessor) : IRequestUser
{
    public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? GroupId => accessor.HttpContext?.User.FindFirstValue("group");
}

/// <summary>Decides about <c>[RequirePermission]</c>.</summary>
internal sealed class ClaimPermissions(IHttpContextAccessor accessor) : IPermissionChecker
{
    public ValueTask<PermissionResult> Check(string permission, object request, CancellationToken cancellationToken)
    {
        var user = accessor.HttpContext?.User;
        return new(user?.Identity?.IsAuthenticated != true ? PermissionResult.NotSignedIn
            : user.HasClaim("permission", permission) ? PermissionResult.Granted
            : PermissionResult.Denied);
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
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestUser, HttpUser>();
        services.AddScoped<IPermissionChecker, ClaimPermissions>();
    }
}
