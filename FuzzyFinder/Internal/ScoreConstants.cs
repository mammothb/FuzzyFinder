namespace FuzzyFinder.Internal;

/// <summary>
/// Scoring constants used by the fuzzy matcher.
/// </summary>
/// <remarks>
/// These values are the ranking contract: changing one changes every score every
/// consumer sees. They are not tuning knobs.
/// </remarks>
internal static class ScoreConstants
{
    /// <summary>Score awarded for each matched character.</summary>
    internal const int Match = 16;

    /// <summary>Penalty for opening a gap between matched characters.</summary>
    internal const int GapStart = -3;

    /// <summary>Penalty for each additional character skipped inside a gap.</summary>
    internal const int GapExtension = -1;

    /// <summary>Bonus for matching at a word boundary.</summary>
    internal const int Boundary = 8;

    /// <summary>Bonus for matching a non-word character.</summary>
    internal const int NonWord = 8;

    /// <summary>Bonus for matching at a camelCase or letter-to-digit boundary.</summary>
    internal const int Camel123 = Boundary + GapExtension;

    /// <summary>Minimum bonus given to characters inside a consecutive run.</summary>
    internal const int Consecutive = -(GapStart + GapExtension);

    /// <summary>Multiplier applied to the bonus of the first pattern character.</summary>
    internal const int FirstCharMultiplier = 2;
}
