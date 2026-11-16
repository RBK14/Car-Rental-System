using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.Api.Modules.Identity.Accounts;

/// <summary>
/// Indefinite lock of an account by an administrator, told apart from the temporary lockout after failed sign-ins by
/// its lockout end: the temporary one ends <c>LockoutDuration</c> from the last failed attempt, this one never ends.
/// </summary>
internal static class AccountLock
{
    /// <summary>Lockout end set by an administrator: the account stays locked until the end is cleared.</summary>
    public static readonly DateTimeOffset LockedByAdministrator = DateTimeOffset.MaxValue;

    /// <summary>
    /// Lockout ends from this instant on count as a lock by an administrator. A day of tolerance below
    /// <see cref="LockedByAdministrator"/>, because PostgreSQL stores <c>timestamptz</c> with microsecond precision,
    /// so the value read back may not be exactly <see cref="DateTimeOffset.MaxValue"/>.
    /// </summary>
    private static readonly DateTimeOffset LockedByAdministratorThreshold = LockedByAdministrator.AddDays(-1);

    /// <summary>
    /// <see langword="true"/> when <paramref name="user"/> was locked by an administrator (whether or not lockout
    /// is currently enabled for the account).
    /// </summary>
    public static bool IsLockedByAdministrator(ApplicationUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.LockoutEnd >= LockedByAdministratorThreshold;
    }
}
