using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;
using CarRental.Api.SharedKernel.Validation;

using Microsoft.AspNetCore.Identity;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Creates a staff member or administrator account. Unlike customer sign-up, it does not sign anybody in.
/// </summary>
internal static class CreateStaffUser
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync)
            .WithName("CreateStaffUser")
            .WithValidation<CreateStaffUserRequest>()
            .Produces<UserResponse>(StatusCodes.Status201Created)
            // InvalidEmail and PasswordTooWeak also come from UserManager, after the validator has passed.
            .ProducesErrors(Errors.Identity.EmailTaken, Errors.Identity.InvalidEmail, Errors.Identity.PasswordTooWeak);

    private static async Task<IResult> HandleAsync(
        CreateStaffUserRequest request,
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var created = await AccountCreation.CreateAsync(
            dbContext,
            userManager,
            () => NewStaffUser(request),
            request.Password,
            request.Role,
            cancellationToken);
        if (created.IsError)
        {
            return created.Errors.ToProblem();
        }

        var user = created.Value;

        return TypedResults.Created(
            linkGenerator.GetPathByName(httpContext, GetUser.Name, new { id = user.Id }),
            new UserResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                [request.Role],
                IsLocked: false));
    }

    private static ApplicationUser NewStaffUser(CreateStaffUserRequest request)
    {
        var email = request.Email.Trim();

        return new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
        };
    }
}
