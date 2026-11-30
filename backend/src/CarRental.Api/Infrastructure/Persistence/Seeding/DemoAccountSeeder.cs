using CarRental.Api.Modules.Identity.Accounts;
using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Creates the <see cref="DemoAccounts"/> with the shared <see cref="SeedOptions.DemoPassword"/>. Each account is
/// created with its role and lock in one transaction, so an interrupted run leaves no half-set-up account, and an
/// existing e-mail is skipped, so an account an administrator has changed since is never touched.
/// </summary>
internal sealed partial class DemoAccountSeeder(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> options,
    ILogger<DemoAccountSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var password = options.Value.DemoPassword;
        if (string.IsNullOrWhiteSpace(password))
        {
            LogPasswordMissing(logger);
            return;
        }

        foreach (var account in DemoAccounts.All)
        {
            await SeedAccountAsync(account, password, cancellationToken);
        }
    }

    private Task SeedAccountAsync(DemoAccount account, string password, CancellationToken cancellationToken) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            async attemptCancellationToken =>
            {
                // A failed attempt may leave the user tracked; a retry must start clean.
                dbContext.ChangeTracker.Clear();

                if (await userManager.FindByEmailAsync(account.Email) is not null)
                {
                    return;
                }

                // Disposing the transaction without a commit rolls it back.
                await using var transaction = await dbContext.Database.BeginTransactionAsync(attemptCancellationToken);

                var user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    EmailConfirmed = true,
                    FirstName = account.FirstName,
                    LastName = account.LastName,
                    PhoneNumber = account.PhoneNumber,
                };

                EnsureSucceeded(await userManager.CreateAsync(user, password), $"Creating {account.Email}");
                EnsureSucceeded(await userManager.AddToRoleAsync(user, account.Role), $"Assigning the {account.Role} role to {account.Email}");

                if (account.Locked)
                {
                    // Same steps as the administrator's lock: enabled lockout, no end date, sessions ended.
                    EnsureSucceeded(await userManager.SetLockoutEnabledAsync(user, enabled: true), $"Enabling the lockout of {account.Email}");
                    EnsureSucceeded(
                        await userManager.SetLockoutEndDateAsync(user, AccountLock.LockedByAdministrator),
                        $"Locking {account.Email}");
                    EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user), $"Renewing the security stamp of {account.Email}");
                }

                await transaction.CommitAsync(attemptCancellationToken);
                LogAccountCreated(logger, account.Email);
            },
            cancellationToken);

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{action} failed: {errors}");
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Seed:DemoPassword is not set, so no demo accounts and reservations were created.")]
    private static partial void LogPasswordMissing(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created demo account {Email}.")]
    private static partial void LogAccountCreated(ILogger logger, string email);
}
