using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Validates <see cref="LookupNameRequest"/>. Reports at most one error, the first rule the name breaks.
/// </summary>
internal sealed class LookupNameRequestValidator : AbstractValidator<LookupNameRequest>
{
    public LookupNameRequestValidator()
    {
        RuleFor(request => request.Name).LookupName();
    }
}
