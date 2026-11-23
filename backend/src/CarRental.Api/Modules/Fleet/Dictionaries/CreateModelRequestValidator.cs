using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Validates <see cref="CreateModelRequest"/>. Each property reports at most one error, the first rule it breaks.
/// Whether the make exists is checked by the database foreign key.
/// </summary>
internal sealed class CreateModelRequestValidator : AbstractValidator<CreateModelRequest>
{
    public CreateModelRequestValidator()
    {
        RuleFor(request => request.MakeId)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithError(Errors.Fleet.MakeRequired);

        RuleFor(request => request.Name).DictionaryName();
    }
}
