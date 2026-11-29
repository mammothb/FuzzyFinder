namespace FuzzyFinder;

/// <summary>
/// How case is handled when matching.
/// </summary>
public enum CaseMode
{
    /// <summary>
    /// Case-insensitive, unless the pattern contains an uppercase character, in which
    /// case the match is case-sensitive.
    /// </summary>
    Smart,

    /// <summary>Always case-insensitive.</summary>
    Ignore,

    /// <summary>Always case-sensitive.</summary>
    Respect,
}
