using System.Text.Json.Serialization;

using CarRental.Api.Infrastructure.ErrorHandling;
using CarRental.Api.Infrastructure.OpenApi;
using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Infrastructure.Persistence.Seeding;
using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Catalog;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel.Time;

using FluentValidation;

using Microsoft.AspNetCore.DataProtection;

namespace CarRental.Api.Infrastructure;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers infrastructure services. Extends <see cref="IHostApplicationBuilder"/> rather than
    /// <see cref="IServiceCollection"/> because the Aspire integration needs the builder (configuration, health checks, telemetry).
    /// </summary>
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddPersistence();
        builder.Services.AddCatalog();
        builder.Services.AddFleet();
        builder.Services.AddReservations();
        builder.Services.AddIdentityModule();
        builder.AddHttpJson();
        builder.AddBusinessCalendar();
        builder.Services.AddIdentityAndAuthorization();
        builder.Services.AddForwardedHeadersFromProxy();
        builder.AddDatabaseSeeding();
        builder.AddErrorHandling();
        builder.AddRequestValidation();
        builder.AddApiDocumentation();

        return builder;
    }

    /// <summary>
    /// JSON of the HTTP API: enums are written and read as their names (e.g. <c>"Confirmed"</c>), not as numbers.
    /// </summary>
    private static void AddHttpJson(this IHostApplicationBuilder builder)
    {
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }

    /// <summary>
    /// FluentValidation validators of all modules (internal ones included), run by <c>.WithValidation&lt;T&gt;()</c> on endpoints.
    /// </summary>
    private static void AddRequestValidation(this IHostApplicationBuilder builder)
    {
        builder.Services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
    }

    /// <summary>
    /// ProblemDetails (RFC 9457) for every error response and <see cref="GlobalExceptionHandler"/> for unhandled
    /// exceptions. Requires <c>app.UseExceptionHandler()</c> and <c>app.UseStatusCodePages()</c> in the pipeline.
    /// </summary>
    private static void AddErrorHandling(this IHostApplicationBuilder builder)
    {
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    }

    private static void AddPersistence(this IHostApplicationBuilder builder)
    {
        // The connection string is resolved when the context is created, not at registration,
        // so hosts (e.g. integration tests) can supply it through configuration late.
        builder.Services.AddDbContext<AppDbContext>((services, options) =>
            AppDbContext.Configure(
                options,
                services.GetRequiredService<IConfiguration>().GetConnectionString(AppDbContext.ConnectionStringName)));

        // Aspire adds health checks, retries and telemetry on top of the registration above.
        builder.EnrichNpgsqlDbContext<AppDbContext>();

        var dataProtection = builder.Services.AddDataProtection().SetApplicationName("CarRental");

        // Writing openapi.json at build time starts the host without a database; keys stay in memory then.
        if (!BuildTimeOpenApi.IsGenerating)
        {
            dataProtection.PersistKeysToDbContext<AppDbContext>();
        }
    }

    /// <summary>
    /// OpenAPI document (<c>/openapi/v1.json</c> in Development, <c>openapi.json</c> written on build) with the error
    /// codes from <c>.ProducesErrors(...)</c> and <c>.WithValidation&lt;T&gt;()</c> in the error response descriptions,
    /// <c>code</c> and <c>codes</c> in the problem schemas, and the session cookie as the
    /// security scheme of endpoints that require authorization.
    /// </summary>
    private static void AddApiDocumentation(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOpenApi(options => options
            .AddOperationTransformer<ErrorCodesOperationTransformer>()
            .AddSchemaTransformer<ErrorCodeSchemaTransformer>()
            .AddDocumentTransformer<CookieSecurityTransformer>()
            .AddOperationTransformer<CookieSecurityTransformer>());
    }

    /// <summary>
    /// The business time zone ("today" for staff views), validated at startup.
    /// </summary>
    private static void AddBusinessCalendar(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<BusinessCalendarOptions>()
            .Bind(builder.Configuration.GetSection(BusinessCalendarOptions.SectionName))
            .Validate(BusinessCalendarOptions.IsValid, "BusinessCalendar:TimeZone must be a known time zone identifier.")
            .ValidateOnStart();
        builder.Services.AddSingleton<BusinessCalendar>();
    }

    private static void AddDatabaseSeeding(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
        builder.Services.AddScoped<DatabaseSeeder>();
        builder.Services.AddScoped<CarPhotoSeeder>();
        builder.Services.AddScoped<DemoAccountSeeder>();
        builder.Services.AddScoped<DemoReservationSeeder>();
    }
}
