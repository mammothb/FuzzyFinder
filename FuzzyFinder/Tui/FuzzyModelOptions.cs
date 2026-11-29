namespace FuzzyFinder.Tui;

/// <summary>
/// Options for the selection model.
/// </summary>
public sealed record FuzzyModelOptions
{
    /// <summary>Whether more than one item can be selected. Defaults to false.</summary>
    public bool MultiSelect { get; init; }

    /// <summary>
    /// How many rows the model exposes at a time. Defaults to 20.
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// Options used when matching and ranking candidates.
    /// </summary>
    public FuzzyOptions Matching { get; init; } = new();
}
