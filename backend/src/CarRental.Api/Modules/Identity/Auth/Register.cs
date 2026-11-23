using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Creates a customer account and signs it in, so the client does not have to log in right after signing up.
/// </summary>
internal static class Register
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/register", HandleAsync)
            .WithName("Register")
            .AllowAnonymous()
            .WithValidation<RegisterRequest>()
            .Produces<CurrentUserResponse>(StatusCodes.Status201Created)
            // InvalidEmail and PasswordTooWeak also come from UserManager, after the validator has passed.
            .ProducesErrors(Errors.Identity.EmailTaken, Errors.Identity.InvalidEmail, Errors.Identity.PasswordTooWeak);

    private static async Task<IResult> HandleAsync(
        RegisterRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await AccountCreation.CreateAsync(
            dbContext,
            userManager,
            () => NewCustomer(request),
            request.Password,
            Roles.Customer,
            cancellationToken);
        if (created.IsError)
        {
            return created.Errors.ToProblem();
        }

        var user = created.Value;
        await signInManager.SignInAsync(user, isPersistent: true);

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetCurrentUser.Name),
            CurrentUserResponse.From(user, [Roles.Customer]));
    }

    private static ApplicationUser NewCustomer(RegisterRequest request)
    {
        var email = request.Email.Trim();

        return new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
        };
    }
}
