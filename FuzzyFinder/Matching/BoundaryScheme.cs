namespace FuzzyFinder;

/// <summary>
/// Scoring schemes that decide which characters count as word boundaries, and therefore
/// how much bonus a match earns.
/// </summary>
/// <remarks>
/// The scheme is chosen by the caller; nothing is detected automatically.
/// </remarks>
public enum BoundaryScheme
{
    /// <summary>
    /// Whitespace and <c>/ , : ; |</c> are word boundaries. The general-purpose choice.
    /// </summary>
    Default,

    /// <summary>
    /// Only path separators are word boundaries, and the text is treated as starting
    /// after a delimiter. Meant for file paths.
    /// </summary>
    Path,

    /// <summary>
    /// Minimal boundary bonuses, for input where chronological order matters more than
    /// match quality (shell history).
    /// </summary>
    History,
}
