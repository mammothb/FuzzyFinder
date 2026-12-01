namespace FuzzyFinder.Tui;

/// <summary>
/// The selection state of a fuzzy picker: the items, the query, the ranked matches,
/// the cursor and the selected set.
/// </summary>
/// <typeparam name="T">The candidate type.</typeparam>
/// <remarks>
/// This type knows nothing about the terminal. It can be driven and tested without
/// one, which is what makes the behaviour of a picker testable.
/// </remarks>
public sealed class FuzzySelectionState<T>
{
    private readonly Func<T, string> _selector;
    private readonly FuzzyStateOptions _options;
    private readonly FuzzyRanker<T> _ranker;
    private readonly HashSet<int> _selected = [];
    private IReadOnlyList<T> _items = [];
    private IReadOnlyList<RankedItem<T>> _ranked = [];
    private int _cursor;

    /// <summary>
    /// Creates a model.
    /// </summary>
    /// <param name="selector">Returns the text to match for a candidate.</param>
    /// <param name="options">Model options, or <see langword="null"/> for the defaults.</param>
    public FuzzySelectionState(Func<T, string> selector, FuzzyStateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(selector);

        _selector = selector;
        _options = options ?? new FuzzyStateOptions();
        PageSize = _options.PageSize;
        _ranker = new FuzzyRanker<T>(_selector, _options.Matching);
    }

    /// <summary>
    /// How many rows the model exposes at a time.
    /// </summary>
    public int PageSize { get; private set; }

    /// <summary>
    /// Sets how many rows the model exposes at a time.
    /// </summary>
    /// <param name="pageSize">The number of rows; at least one.</param>
    public void SetPageSize(int pageSize) => PageSize = Math.Max(1, pageSize);

    /// <summary>The current query.</summary>
    public string Query { get; private set; } = string.Empty;

    /// <summary>The number of matching candidates.</summary>
    public int MatchCount => _ranked.Count;

    /// <summary>The number of candidates in total.</summary>
    public int TotalCount => _items.Count;

    /// <summary>The number of selected candidates.</summary>
    public int SelectedCount => _selected.Count;

    /// <summary>Whether more than one candidate can be selected.</summary>
    public bool IsMultiSelect => _options.MultiSelect;

    /// <summary>Whether the candidate order is reversed.</summary>
    public bool IsReversed { get; private set; }

    /// <summary>Whether the session was abandoned.</summary>
    public bool IsAborted { get; private set; }

    /// <summary>
    /// The index of the cursor within the ranked matches.
    /// </summary>
    /// <remarks>
    /// The cursor follows the item it was on while that item keeps matching.
    /// When it stops matching, the cursor falls back to the last match.
    /// </remarks>
    public int Cursor
    {
        get => _cursor;
        set => _cursor = Math.Clamp(value, 0, Math.Max(0, _ranked.Count - 1));
    }

    /// <summary>
    /// The index of the first row the model exposes, which follows the cursor.
    /// </summary>
    public int FirstVisibleIndex => VisibleRange().Start;

    /// <summary>
    /// The match the cursor is on, or <see langword="null"/> when nothing matches.
    /// </summary>
    public RankedItem<T>? Current =>
        _ranked.Count > 0 ? _ranked[Math.Clamp(_cursor, 0, _ranked.Count - 1)] : null;

    /// <summary>
    /// Replaces the candidates and re-ranks them.
    /// </summary>
    /// <param name="items">The candidates.</param>
    /// <remarks>The cursor starts on the last candidate.</remarks>
    public void SetItems(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        _items = items;
        _selected.Clear();
        _cursor = Math.Max(0, items.Count - 1);
        ReRank();
    }

    /// <summary>
    /// Sets the query and re-ranks the candidates.
    /// </summary>
    /// <param name="query">The query.</param>
    public void SetQuery(string query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query == Query)
        {
            return;
        }

        Query = query;
        ReRank();
    }

    /// <summary>
    /// Moves the cursor.
    /// </summary>
    /// <param name="delta">How many rows to move; negative moves up.</param>
    public void MoveCursor(int delta) => Cursor += delta;

    /// <summary>
    /// Toggles the selection of the current row.
    /// </summary>
    public void ToggleSelection()
    {
        if (_ranked.Count == 0)
        {
            return;
        }

        int index = _ranked[_cursor].Index;

        if (!_selected.Remove(index))
        {
            _selected.Add(index);
        }
    }

    /// <summary>
    /// Selects every match, or clears the selection when everything is selected.
    /// </summary>
    public void ToggleAll()
    {
        if (_ranked.Count == 0)
        {
            return;
        }

        if (_selected.Count == _ranked.Count)
        {
            _selected.Clear();
            return;
        }

        foreach (RankedItem<T> item in _ranked)
        {
            _selected.Add(item.Index);
        }
    }

    /// <summary>
    /// Reverses the order of the candidates and re-ranks them.
    /// </summary>
    public void Reverse()
    {
        IsReversed = !IsReversed;
        ReRank();
    }

    /// <summary>
    /// Abandons the session; <see cref="Accept"/> then reports an abort.
    /// </summary>
    public void Abort() => IsAborted = true;

    /// <summary>
    /// The rows the model exposes, following the cursor.
    /// </summary>
    public IReadOnlyList<FuzzyRow> GetVisibleRows()
    {
        (int start, int end) = VisibleRange();
        List<FuzzyRow> rows = new(end - start);

        for (int i = start; i < end; i++)
        {
            rows.Add(ToRow(_ranked[i]));
        }

        return rows;
    }

    /// <summary>
    /// Accepts the current selection.
    /// </summary>
    /// <remarks>
    /// In single-select mode the cursor row is accepted. In multi-select mode the
    /// selected rows are accepted, best match first; nothing is accepted when no row
    /// was selected.
    /// </remarks>
    public FuzzySelectionResult<T> Accept()
    {
        if (IsAborted)
        {
            return new FuzzySelectionResult<T> { IsAborted = true };
        }

        if (!_options.MultiSelect)
        {
            if (_ranked.Count == 0)
            {
                return new FuzzySelectionResult<T>();
            }

            RankedItem<T> current = _ranked[_cursor];

            return new FuzzySelectionResult<T>
            {
                Selections =
                [
                    new FuzzySelection<T>(current.Item, current.Index, current.Positions),
                ],
            };
        }

        List<FuzzySelection<T>> selections = [];

        foreach (RankedItem<T> item in _ranked)
        {
            if (_selected.Contains(item.Index))
            {
                selections.Add(new FuzzySelection<T>(item.Item, item.Index, item.Positions));
            }
        }

        // The matches are ranked with the best one last, so the selections are
        // handed back best first.
        selections.Reverse();

        return new FuzzySelectionResult<T> { Selections = selections };
    }

    private void ReRank()
    {
        int previous = _ranked.Count > _cursor ? _ranked[_cursor].Index : -1;

        _ranked = _ranker.Rank(IsReversed ? Reversed(_items) : _items, Query);

        _cursor = previous >= 0 ? IndexOf(previous) : -1;

        if (_cursor < 0)
        {
            // The tracked item stopped matching: the cursor falls back to the
            // last match, which is the best one.
            _cursor = Math.Max(0, _ranked.Count - 1);
        }
    }

    private int IndexOf(int index)
    {
        for (int i = 0; i < _ranked.Count; i++)
        {
            if (_ranked[i].Index == index)
            {
                return i;
            }
        }

        return -1;
    }

    private (int Start, int End) VisibleRange()
    {
        int count = _ranked.Count;

        if (count == 0)
        {
            return (0, 0);
        }

        int page = Math.Max(1, PageSize);
        int start = Math.Clamp(_cursor - (page / 2), 0, Math.Max(0, count - page));

        return (start, Math.Min(count, start + page));
    }

    private FuzzyRow ToRow(RankedItem<T> item) =>
        new(_selector(item.Item), ToHighlights(item.Positions), _selected.Contains(item.Index));

    private static List<HighlightRange> ToHighlights(IReadOnlyList<int> positions)
    {
        if (positions.Count == 0)
        {
            return [];
        }

        List<HighlightRange> ranges = [];
        int start = positions[0];
        int previous = positions[0];

        for (int i = 1; i < positions.Count; i++)
        {
            int position = positions[i];

            if (position != previous + 1)
            {
                ranges.Add(new HighlightRange(start, previous - start + 1));
                start = position;
            }

            previous = position;
        }

        ranges.Add(new HighlightRange(start, previous - start + 1));

        return ranges;
    }

    private static T[] Reversed(IReadOnlyList<T> items)
    {
        T[] reversed = new T[items.Count];

        for (int i = 0; i < items.Count; i++)
        {
            reversed[i] = items[items.Count - 1 - i];
        }

        return reversed;
    }
}
