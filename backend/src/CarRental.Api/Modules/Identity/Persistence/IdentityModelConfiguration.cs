using CarRental.Api.Modules.Identity.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Persistence;

/// <summary>
/// Maps ASP.NET Core Identity tables to the <c>identity</c> schema with the names from the ERD.
/// Must run after <c>IdentityDbContext.OnModelCreating</c>, which sets the framework defaults.
/// </summary>
internal static class IdentityModelConfiguration
{
    public const string Schema = "identity";

    /// <summary>
    /// Maximum length of first and last name columns.
    /// </summary>
    public const int NameMaxLength = 100;

    /// <summary>
    /// Maximum length of the e-mail address. Also the length of the <c>email</c> and <c>user_name</c> columns of Identity.
    /// </summary>
    public const int EmailMaxLength = 256;

    public static ModelBuilder ConfigureIdentity(this ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(user =>
        {
            user.ToTable("users", Schema);
            user.Property(u => u.FirstName).HasMaxLength(NameMaxLength);
            user.Property(u => u.LastName).HasMaxLength(NameMaxLength);

            // Identity names its indexes explicitly (EmailIndex, UserNameIndex), which bypasses the snake_case convention.
            // NormalizedEmail is a candidate key (BCNF); Identity's default index is non-unique and RequireUniqueEmail
            // only checks in code, so the database enforces uniqueness here.
            user.HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName("ix_users_normalized_email");
            user.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        });

        builder.Entity<IdentityRole<long>>(role =>
        {
            role.ToTable("roles", Schema);
            role.HasIndex(r => r.NormalizedName).HasDatabaseName("ix_roles_normalized_name");
        });

        builder.Entity<IdentityUserRole<long>>().ToTable("user_roles", Schema);
        builder.Entity<IdentityUserClaim<long>>().ToTable("user_claims", Schema);
        builder.Entity<IdentityUserLogin<long>>().ToTable("user_logins", Schema);
        builder.Entity<IdentityUserToken<long>>().ToTable("user_tokens", Schema);
        builder.Entity<IdentityRoleClaim<long>>().ToTable("role_claims", Schema);

        return builder;
    }
}
