using System.Reflection;

namespace CarRental.Api.Infrastructure.OpenApi;

internal static class BuildTimeOpenApi
{
    /// <summary>
    /// <see langword="true"/> when the app is started by the build only to write <c>openapi.json</c>
    /// (Microsoft.Extensions.ApiDescription.Server). There is no database then, so startup work that needs one is skipped.
    /// </summary>
    public static bool IsGenerating { get; } = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
