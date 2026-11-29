namespace FuzzyFinder;

/// <summary>
/// Matching modes.
/// </summary>
public enum FuzzyMode
{
    /// <summary>
    /// Characters of the pattern must appear in the text in order, with gaps allowed.
    /// The general-purpose fuzzy match.
    /// </summary>
    Fuzzy,

    /// <summary>The pattern must appear in the text as a contiguous substring.</summary>
    Exact,

    /// <summary>The pattern must appear at the start of the text.</summary>
    Prefix,

    /// <summary>The pattern must appear at the end of the text.</summary>
    Suffix,

    /// <summary>The pattern must equal the text.</summary>
    Equal,
}
