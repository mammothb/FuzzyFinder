namespace FuzzyFinder.Tui;

/// <summary>
/// A run of characters in a row that matched the query.
/// </summary>
/// <param name="Start">Index of the first character of the run.</param>
/// <param name="Length">The number of characters in the run.</param>
public sealed record HighlightRange(int Start, int Length);

/// <summary>
/// A row to display: the text, the ranges that matched, and whether it is selected.
/// </summary>
/// <param name="Text">The text to display.</param>
/// <param name="Highlights">The runs of characters that matched the query.</param>
/// <param name="IsSelected">Whether the row is selected.</param>
public sealed record FuzzyRow(
    string Text,
    IReadOnlyList<HighlightRange> Highlights,
    bool IsSelected
)
{
    /// <inheritdoc />
    public override string ToString() => Text;
}
