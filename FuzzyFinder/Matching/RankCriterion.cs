namespace FuzzyFinder;

/// <summary>
/// Criteria used to order candidates whose match scores are equal.
/// </summary>
/// <remarks>
/// The first criterion in the list is the most significant. The index of a candidate
/// in the input is always the final, implicit tie-break, so ordering is total and
/// stable.
/// </remarks>
public enum RankCriterion
{
    /// <summary>Match score, higher is better.</summary>
    Score,

    /// <summary>Match score, lower is better.</summary>
    NegScore,

    /// <summary>Start of the match, earlier is better.</summary>
    Begin,

    /// <summary>Start of the match, later is better.</summary>
    NegBegin,

    /// <summary>End of the match, earlier is better.</summary>
    End,

    /// <summary>End of the match, later is better.</summary>
    NegEnd,

    /// <summary>Length of the text, shorter is better.</summary>
    Length,

    /// <summary>Length of the text, longer is better.</summary>
    NegLength,

    /// <summary>Position of the candidate in the input, earlier is better.</summary>
    Index,

    /// <summary>Position of the candidate in the input, later is better.</summary>
    NegIndex,

    /// <summary>
    /// Matches that begin inside the last path segment are preferred over matches that
    /// begin in a directory component.
    /// </summary>
    PathName,

    /// <summary>The inverse of <see cref="PathName"/>.</summary>
    NegPathName,
}
