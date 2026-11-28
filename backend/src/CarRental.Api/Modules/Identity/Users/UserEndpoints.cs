namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Account administration: browsing all accounts with their counts, creating staff and administrator accounts,
/// changing their role, and locking and unlocking accounts. Mapped into the admin route group, whose policy authorizes every endpoint here.
/// </summary>
/// <remarks>
/// Role changes and locks renew the security stamp of the account, so its existing sessions end within
/// <c>SecurityStampValidationInterval</c>. Administrators cannot change the role of or lock their own account,
/// so the last administrator cannot lock themselves out of the back office by mistake.
/// </remarks>
internal static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListUsers.Map(group);
        GetUserCounts.Map(group);
        GetUser.Map(group);
        CreateStaffUser.Map(group);
        ChangeUserRole.Map(group);
        LockUser.Map(group);
        UnlockUser.Map(group);

        return group;
    }
}
