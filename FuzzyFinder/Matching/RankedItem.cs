namespace FuzzyFinder;

/// <summary>
/// A candidate together with the result of matching it against the query.
/// </summary>
/// <param name="Item">The candidate.</param>
/// <param name="Score">The match score. Higher is better.</param>
/// <param name="Start">Index of the first matched character.</param>
/// <param name="End">Index after the last matched character.</param>
/// <param name="Positions">Indices of the matched characters, in ascending order.</param>
/// <param name="Index">Position of the candidate in the input it was ranked from.</param>
public sealed record RankedItem<T>(
    T Item,
    int Score,
    int Start,
    int End,
    IReadOnlyList<int> Positions,
    int Index
);
