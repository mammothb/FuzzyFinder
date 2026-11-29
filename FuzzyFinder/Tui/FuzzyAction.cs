namespace FuzzyFinder.Tui;

/// <summary>
/// What a key press means to the selection model.
/// </summary>
public enum FuzzyAction
{
    /// <summary>The key is not bound to an action.</summary>
    None,

    /// <summary>Accept the current selection.</summary>
    Accept,

    /// <summary>Abandon the session.</summary>
    Abort,

    /// <summary>Clear the query.</summary>
    ClearQuery,

    /// <summary>Delete the previous word of the query.</summary>
    DeleteWord,

    /// <summary>Move the cursor one row up.</summary>
    MoveUp,

    /// <summary>Move the cursor one row down.</summary>
    MoveDown,

    /// <summary>Move the cursor a page up.</summary>
    PageUp,

    /// <summary>Move the cursor a page down.</summary>
    PageDown,

    /// <summary>Move the cursor to the first row.</summary>
    First,

    /// <summary>Move the cursor to the last row.</summary>
    Last,

    /// <summary>Toggle the selection of the current row.</summary>
    Toggle,

    /// <summary>Select every match, or clear the selection.</summary>
    ToggleAll,

    /// <summary>Reverse the order of the candidates.</summary>
    Reverse,
}
