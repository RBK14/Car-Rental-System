using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Infrastructure.Security;

internal static class SecurityServiceCollectionExtensions
{
    /// <summary>
    /// Maximum number of consecutive failed sign-ins before the account is locked out.
    /// </summary>
    public const int MaxFailedAccessAttempts = 5;

    /// <summary>
    /// How long a locked-out account stays locked.
    /// </summary>
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Session lifetime; sliding, so it is renewed while the user is active.
    /// </summary>
    public static readonly TimeSpan SessionDuration = TimeSpan.FromDays(14);

    /// <summary>
    /// How often a session cookie is checked against the user's current security stamp. Locking an account and
    /// changing its role renew the stamp, so the existing sessions of that user end within this interval instead of
    /// keeping the old roles until the cookie expires (Identity's default interval is 30 minutes). The cost is one
    /// user lookup (and a cookie renewal with fresh role claims) per interval for each active session.
    /// </summary>
    public static readonly TimeSpan SecurityStampValidationInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Minimum password length. Passwords also need an uppercase letter, a lowercase letter, a digit and a special character.
    /// </summary>
    public const int MinPasswordLength = 8;

    /// <summary>
    /// Configuration key of the extra proxy networks (CIDR) trusted to send forwarded headers.
    /// </summary>
    public const string KnownNetworksKey = "ForwardedHeaders:KnownNetworks";

    /// <summary>
    /// ASP.NET Core Identity with cookie sign-in and the role policies.
    /// Requires <c>app.UseAuthentication()</c> and <c>app.UseAuthorization()</c> in the pipeline.
    /// </summary>
    /// <remarks>
    /// The API never redirects: an anonymous request to a protected endpoint gets 401 and a request without the
    /// required role gets 403. Only the status is set here; <c>UseStatusCodePages</c> writes the ProblemDetails body.
    /// </remarks>
    public static IServiceCollection AddIdentityAndAuthorization(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = MinPasswordLength;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = MaxFailedAccessAttempts;
                options.Lockout.DefaultLockoutTimeSpan = LockoutDuration;
            })
            .AddRoles<IdentityRole<long>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

        services.ConfigureApplicationCookie(ConfigureSessionCookie);
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = SecurityStampValidationInterval);

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicy.Staff, policy => policy.RequireRole(Roles.Staff, Roles.Admin))
            .AddPolicy(AuthPolicy.Admin, policy => policy.RequireRole(Roles.Admin))
            .AddPolicy(AuthPolicy.Customer, policy => policy.RequireRole(Roles.Customer));

        return services;
    }

    /// <summary>
    /// Behind Caddy, which terminates TLS, the API sees plain HTTP from the proxy; <c>X-Forwarded-Proto</c> and
    /// <c>X-Forwarded-For</c> restore the original scheme and client address. Requires <c>app.UseForwardedHeaders()</c>
    /// first in the pipeline.
    /// </summary>
    /// <remarks>
    /// The headers are trusted from loopback (the defaults of <see cref="ForwardedHeadersOptions"/>) and from the
    /// networks in <see cref="KnownNetworksKey"/> (CIDR, e.g. the Docker network of a containerized Caddy); anyone else
    /// could forge them.
    /// </remarks>
    public static IServiceCollection AddForwardedHeadersFromProxy(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

                foreach (var network in configuration.GetSection(KnownNetworksKey).Get<string[]>() ?? [])
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
                }
            });

        return services;
    }

    private static void ConfigureSessionCookie(CookieAuthenticationOptions options)
    {
        // Not readable from JavaScript (XSS cannot steal the session), always marked Secure so it is sent only over
        // HTTPS, and sent only on same-site requests (CSRF); Strict works because the SPA and the API share one domain.
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = SessionDuration;
        options.SlidingExpiration = true;

        // Only the existing delegates are replaced, so the security stamp validation set up by Identity stays.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    }
}
