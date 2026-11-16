using System.Linq.Expressions;

using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Accounts;

/// <summary>
/// Search phrase filter of the account lists. The phrase is split into words and every word must occur
/// (case-insensitively) in the first name, last name or e-mail, so "Jan Kowalski" and "kowalski jan" both find
/// Jan Kowalski although no single column holds the whole phrase.
/// </summary>
internal static class AccountSearch
{
    private static readonly char[] PhoneSeparators = [' ', '-'];

    /// <summary>
    /// Accounts matching every word of <paramref name="search"/>; all accounts for an empty or whitespace phrase.
    /// </summary>
    /// <param name="users">Accounts to filter.</param>
    /// <param name="search">Search phrase, at most <see cref="LikePattern.SearchMaxLength"/> characters.</param>
    /// <param name="includePhoneNumber">
    /// Also match the whole phrase against the phone number, with spaces and hyphens ignored on both sides, so
    /// "600 123 456" finds "+48 600-123-456".
    /// </param>
    public static IQueryable<ApplicationUser> MatchingSearch(
        this IQueryable<ApplicationUser> users,
        string? search,
        bool includePhoneNumber = false)
    {
        ArgumentNullException.ThrowIfNull(users);

        if (string.IsNullOrWhiteSpace(search))
        {
            return users;
        }

        var words = search
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => WordMatches(LikePattern.Contains(word)))
            .ToList();

        // One predicate per word joined with AND. Built as an expression tree rather than patterns.All(...) over a
        // parameter array, which Npgsql cannot translate (the array would need two column type mappings at once).
        var parameter = words[0].Parameters[0];
        var body = words.Skip(1).Aggregate(
            words[0].Body,
            (all, word) => Expression.AndAlso(all, ParameterReplacer.Replace(word, parameter)));

        var phoneDigits = string.Concat(search.Split(PhoneSeparators, StringSplitOptions.RemoveEmptyEntries));
        if (includePhoneNumber && phoneDigits.Length > 0)
        {
            body = Expression.OrElse(body, ParameterReplacer.Replace(PhoneMatches(LikePattern.Contains(phoneDigits)), parameter));
        }

        return users.Where(Expression.Lambda<Func<ApplicationUser, bool>>(body, parameter));
    }

    private static Expression<Func<ApplicationUser, bool>> WordMatches(string pattern) =>
        user => EF.Functions.ILike(user.FirstName, pattern, LikePattern.EscapeCharacter)
            || EF.Functions.ILike(user.LastName, pattern, LikePattern.EscapeCharacter)
            || EF.Functions.ILike(user.Email!, pattern, LikePattern.EscapeCharacter);

    // The phone expression must stay as written: Npgsql translates it to replace(replace(...)).
    private static Expression<Func<ApplicationUser, bool>> PhoneMatches(string pattern) =>
        user => EF.Functions.ILike(user.PhoneNumber!.Replace(" ", "").Replace("-", ""), pattern, LikePattern.EscapeCharacter);

    /// <summary>Rebinds the body of a predicate to another parameter, so predicates can be combined into one lambda.</summary>
    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        public static Expression Replace(Expression<Func<ApplicationUser, bool>> predicate, ParameterExpression parameter) =>
            new ParameterReplacer(predicate.Parameters[0], parameter).Visit(predicate.Body);

        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
