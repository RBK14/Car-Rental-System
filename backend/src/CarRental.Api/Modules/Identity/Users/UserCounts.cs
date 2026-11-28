namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Numbers for the tabs and tiles of the user list.
/// </summary>
/// <param name="All">All accounts, customers included.</param>
/// <param name="Staff">Accounts with the Staff role.</param>
/// <param name="Admins">Accounts with the Admin role.</param>
/// <param name="Locked">
/// Accounts that cannot sign in now: locked by an administrator, or temporarily locked out after failed sign-ins (the
/// same rule as <c>isLocked</c> in the list).
/// </param>
internal sealed record UserCounts(int All, int Staff, int Admins, int Locked);
