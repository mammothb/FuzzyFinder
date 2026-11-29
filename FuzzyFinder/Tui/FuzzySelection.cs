namespace FuzzyFinder.Tui;

/// <summary>
/// A selected candidate: the item, its position in the input it was ranked from, and
/// the characters that matched.
/// </summary>
/// <typeparam name="T">The candidate type.</typeparam>
/// <param name="Item">The selected item.</param>
/// <param name="Index">Position of the item in the input it was ranked from.</param>
/// <param name="Positions">Indices of the matched characters, in ascending order.</param>
public sealed record FuzzySelection<T>(T Item, int Index, IReadOnlyList<int> Positions);

/// <summary>
/// The outcome of a selection session.
/// </summary>
/// <typeparam name="T">The candidate type.</typeparam>
public sealed record FuzzySelectionResult<T>
{
    /// <summary>Whether the user aborted the session.</summary>
    public bool IsAborted { get; init; }

    /// <summary>The selected items, best match first.</summary>
    public IReadOnlyList<FuzzySelection<T>> Selections { get; init; } = [];
}
