namespace FuzzyFinder.Internal;

/// <summary>
/// Options resolved for one match: the effective case sensitivity and the bonus table
/// for the scheme.
/// </summary>
internal sealed record MatchOptions
{
    /// <summary>Whether the match compares characters case-sensitively.</summary>
    internal bool CaseSensitive { get; init; }

    /// <summary>Bonus table for the selected boundary scheme.</summary>
    internal BonusTable BonusTable { get; init; } = BonusTable.For(BoundaryScheme.Default);

    /// <summary>
    /// Resolves the effective options for a pattern. Smart case is decided here and
    /// nowhere else.
    /// </summary>
    internal static MatchOptions Resolve(FuzzyOptions options, string pattern)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pattern);

        bool caseSensitive = options.Case switch
        {
            CaseMode.Respect => true,
            CaseMode.Ignore => false,
            _ => ContainsUppercase(pattern),
        };

        return new MatchOptions
        {
            CaseSensitive = caseSensitive,
            BonusTable = BonusTable.For(options.Scheme),
        };
    }

    private static bool ContainsUppercase(string pattern)
    {
        foreach (char c in pattern)
        {
            if (char.IsUpper(c))
            {
                return true;
            }
        }

        return false;
    }
}
