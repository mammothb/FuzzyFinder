using Terminal.Gui.Input;

namespace FuzzyFinder.Tui;

/// <summary>
/// The keys that drive a selection session.
/// </summary>
/// <remarks>
/// The bindings are data, so a host can remap them without touching the model.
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

    /// <summary>Moves the cursor one row up.</summary>
    public Key MoveUp { get; init; } = Key.CursorUp;

    /// <summary>Moves the cursor one row down.</summary>
    public Key MoveDown { get; init; } = Key.CursorDown;

    /// <summary>Moves the cursor a page up.</summary>
    public Key PageUp { get; init; } = Key.PageUp;

    /// <summary>Moves the cursor a page down.</summary>
    public Key PageDown { get; init; } = Key.PageDown;

    /// <summary>Moves the cursor to the first row.</summary>
    public Key First { get; init; } = Key.Home;

    /// <summary>Moves the cursor to the last row.</summary>
    public Key Last { get; init; } = Key.End;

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

        if (key.Equals(MoveUp))
        {
            return FuzzyAction.MoveUp;
        }

        if (key.Equals(MoveDown))
        {
            return FuzzyAction.MoveDown;
        }

        if (key.Equals(PageUp))
        {
            return FuzzyAction.PageUp;
        }

        if (key.Equals(PageDown))
        {
            return FuzzyAction.PageDown;
        }

        if (key.Equals(First))
        {
            return FuzzyAction.First;
        }

        if (key.Equals(Last))
        {
            return FuzzyAction.Last;
        }

        return null;
    }
}
