namespace CarRental.Api.Modules.Identity.Auth;

/// <summary>
/// Customer sign-up, sign-in and sign-out with the Identity session cookie, and the signed-in user with their profile.
/// The cookie is always persistent; its lifetime and flags are set in <c>AddIdentityAndAuthorization</c>.
/// </summary>
internal static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        Register.Map(group);
        Login.Map(group);
        Logout.Map(group);
        GetCurrentUser.Map(group);
        UpdateProfile.Map(group);

        return group;
    }
}
