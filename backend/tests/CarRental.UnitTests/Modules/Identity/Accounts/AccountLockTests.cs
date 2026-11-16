using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.UnitTests.Modules.Identity.Accounts;

public class AccountLockTests
{
    [Fact]
    public void IsLockedByAdministrator_NoLockoutEnd_IsFalse()
    {
        Assert.False(AccountLock.IsLockedByAdministrator(new ApplicationUser { LockoutEnd = null }));
    }

    [Fact]
    public void IsLockedByAdministrator_TemporaryLockout_IsFalse()
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5) };

        Assert.False(AccountLock.IsLockedByAdministrator(user));
    }

    [Fact]
    public void IsLockedByAdministrator_PastLockoutEnd_IsFalse()
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(-5) };

        Assert.False(AccountLock.IsLockedByAdministrator(user));
    }

    [Fact]
    public void IsLockedByAdministrator_MaxValue_IsTrue()
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.MaxValue };

        Assert.True(AccountLock.IsLockedByAdministrator(user));
    }

    // PostgreSQL stores timestamptz with microsecond precision, so MaxValue may come back slightly smaller.
    [Theory]
    [InlineData(1)]
    [InlineData(1_000_000)]
    public void IsLockedByAdministrator_MaxValueRoundedToMicroseconds_IsTrue(long microseconds)
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.MaxValue.AddTicks(-microseconds * 10) };

        Assert.True(AccountLock.IsLockedByAdministrator(user));
    }

    [Fact]
    public void IsLockedByAdministrator_AtTolerance_IsTrue()
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.MaxValue.AddDays(-1) };

        Assert.True(AccountLock.IsLockedByAdministrator(user));
    }

    [Fact]
    public void IsLockedByAdministrator_BeyondTolerance_IsFalse()
    {
        var user = new ApplicationUser { LockoutEnd = DateTimeOffset.MaxValue.AddDays(-1).AddTicks(-1) };

        Assert.False(AccountLock.IsLockedByAdministrator(user));
    }

    [Fact]
    public void IsLockedByAdministrator_NullUser_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AccountLock.IsLockedByAdministrator(null!));
    }
}
