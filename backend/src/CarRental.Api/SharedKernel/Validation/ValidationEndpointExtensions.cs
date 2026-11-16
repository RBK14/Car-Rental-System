using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using FluentValidation;

namespace CarRental.Api.SharedKernel.Validation;

/// <summary>
/// Runs FluentValidation before the endpoint handler. There is no mediator pipeline, so the endpoint filter
/// pipeline plays that role: the handler receives only requests that passed validation.
/// </summary>
internal static class ValidationEndpointExtensions
{
    /// <summary>
    /// Validates the <typeparamref name="TRequest"/> argument with its <see cref="IValidator{T}"/> and returns
    /// 400 (<c>Validation.Failed</c>, codes per field) when it is invalid. Also documents the 400 response in OpenAPI
    /// together with the error codes of the validator's rules, so the list cannot drift from the rules.
    /// </summary>
    /// <remarks>
    /// Only codes set on the rules (<c>.WithError(...)</c>) are documented; rules of child validators are not.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// At startup, when the handler has no <typeparamref name="TRequest"/> parameter or no validator is registered for it.
    /// </exception>
    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder
            .AddEndpointFilterFactory(CreateFilter<TRequest>)
            .ProducesValidationProblem()
            .Add(DocumentErrorCodes<TRequest>);

        return builder;
    }

    // Endpoint metadata is built once at startup; the validator is resolved only to read its rules.
    private static void DocumentErrorCodes<TRequest>(EndpointBuilder endpoint)
    {
        using var scope = endpoint.ApplicationServices.CreateScope();

        // A missing validator is reported by the filter factory, which fails the endpoint at startup.
        if (scope.ServiceProvider.GetService<IValidator<TRequest>>() is not { } validator)
        {
            return;
        }

        var errors = validator.CreateDescriptor().Rules
            .SelectMany(rule => rule.Components)
            .Select(component => component.ErrorCode)
            .Where(code => !string.IsNullOrEmpty(code))
            .Distinct(StringComparer.Ordinal)
            .Select(code => Error.Validation(code, code))
            .ToList();

        if (errors.Count > 0)
        {
            endpoint.Metadata.Add(new ProducesErrorsMetadata(errors));
        }
    }

    // Runs once per endpoint when the endpoint is built, so misconfiguration fails at startup, not on the first request.
    private static EndpointFilterDelegate CreateFilter<TRequest>(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var index = Array.FindIndex(context.MethodInfo.GetParameters(), parameter => parameter.ParameterType == typeof(TRequest));
        if (index < 0)
        {
            throw new InvalidOperationException(
                $"Endpoint handler '{context.MethodInfo.Name}' has no parameter of type {typeof(TRequest).Name} to validate.");
        }

        if (context.ApplicationServices.GetService<IServiceProviderIsService>()?.IsService(typeof(IValidator<TRequest>)) == false)
        {
            throw new InvalidOperationException($"No validator is registered for {typeof(TRequest).Name}.");
        }

        return async invocation =>
        {
            // A missing body is rejected by model binding before filters run; a null optional body has nothing to validate.
            if (invocation.GetArgument<TRequest>(index) is not { } request)
            {
                return await next(invocation);
            }

            var validator = invocation.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
            var result = await validator.ValidateAsync(request, invocation.HttpContext.RequestAborted);

            return result.IsValid ? await next(invocation) : result.ToErrors().ToProblem();
        };
    }
}
