using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Validates <see cref="DictionaryNameRequest"/>. Reports at most one error, the first rule the name breaks.
/// </summary>
internal sealed class DictionaryNameRequestValidator : AbstractValidator<DictionaryNameRequest>
{
    public DictionaryNameRequestValidator()
    {
        RuleFor(request => request.Name).DictionaryName();
    }
}
