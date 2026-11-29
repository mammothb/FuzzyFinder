using Terminal.Gui.Input;

namespace FuzzyFinder.Tui;

/// <summary>
/// The keys that drive a selection session.
/// </summary>
/// <remarks>
/// The bindings are data, so a host can remap them without touching the model.
/// Movement keys are deliberately absent: they belong to the list widget that
/// displays the rows.
/// </remarks>
public sealed record FuzzyKeyMap
{
    /// <summary>Accepts the current selection.</summary>
    public Key Accept { get; init; } = Key.Enter;

    /// <summary>Abandons the session.</summary>
    public Key Abort { get; init; } = Key.Esc;

    /// <summary>Clears the query.</summary>
    public Key ClearQuery { get; init; } = Key.U.WithCtrl;

    /// <summary>Deletes the previous word of the query.</summary>
    public Key DeleteWord { get; init; } = Key.W.WithCtrl;

    /// <summary>Toggles the selection of the current row.</summary>
    public Key Toggle { get; init; } = Key.Tab;

    /// <summary>Selects every match, or clears the selection.</summary>
    public Key ToggleAll { get; init; } = Key.Space.WithCtrl;

    /// <summary>Reverses the order of the candidates.</summary>
    public Key Reverse { get; init; } = Key.R.WithCtrl;

    /// <summary>The default bindings.</summary>
    public static FuzzyKeyMap Default { get; } = new();

    /// <summary>
    /// The action a key is bound to, or <see langword="null"/> when it is not bound.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    public FuzzyAction? ActionFor(Key key)
    {
        if (key.Equals(Accept))
        {
            return FuzzyAction.Accept;
        }

        if (key.Equals(Abort))
        {
            return FuzzyAction.Abort;
        }

        if (key.Equals(ClearQuery))
        {
            return FuzzyAction.ClearQuery;
        }

        if (key.Equals(DeleteWord))
        {
            return FuzzyAction.DeleteWord;
        }

        if (key.Equals(Toggle))
        {
            return FuzzyAction.Toggle;
        }

        if (key.Equals(ToggleAll))
        {
            return FuzzyAction.ToggleAll;
        }

        if (key.Equals(Reverse))
        {
            return FuzzyAction.Reverse;
        }

        return null;
    }
}
