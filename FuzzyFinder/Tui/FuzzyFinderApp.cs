using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.Time;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace FuzzyFinder.Tui;

/// <summary>
/// Options for the terminal host.
/// </summary>
public sealed record FuzzyTuiOptions
{
    /// <summary>The window title. Defaults to an empty title.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// How many rows to show at a time. Zero, the default, means as many as fit
    /// on the screen.
    /// </summary>
    public int PageSize { get; init; }

    /// <summary>Whether more than one item can be selected. Defaults to false.</summary>
    public bool MultiSelect { get; init; }

    /// <summary>The key bindings. Defaults to <see cref="FuzzyKeyMap.Default"/>.</summary>
    public FuzzyKeyMap Keys { get; init; } = FuzzyKeyMap.Default;

    /// <summary>
    /// The colour of the characters that matched the query. Defaults to a cyan.
    /// </summary>
    public Color MatchColor { get; init; } = new(0x4E, 0xC9, 0xB0, 0xFF);
}

/// <summary>
/// An embeddable fuzzy picker: shows a query line and the matching candidates, and
/// returns what the user selected.
/// </summary>
/// <typeparam name="T">The candidate type.</typeparam>
public sealed class FuzzyFinderApp<T>
{
    private readonly FuzzyTuiOptions _options;
    private readonly Func<T, string> _selector;

    /// <summary>
    /// Creates a host.
    /// </summary>
    /// <param name="options">Host options.</param>
    /// <param name="selector">Returns the text to display for a candidate.</param>
    public FuzzyFinderApp(FuzzyTuiOptions options, Func<T, string> selector)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(selector);

        _options = options;
        _selector = selector;
    }

    /// <summary>
    /// Runs the picker and returns the selection.
    /// </summary>
    /// <param name="items">The candidates to choose from.</param>
    /// <returns>
    /// The selection. <see cref="FuzzySelectionResult{T}.IsAborted"/> is true
    /// when the user abandoned the session.
    /// </returns>
    /// <remarks>
    /// This blocks until the session ends, because the terminal owns the thread
    /// while the picker is up. Use <see cref="RunAsync"/> to keep the calling
    /// thread free.
    /// </remarks>
    public FuzzySelectionResult<T> Run(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        FuzzySelectionState<T> model = new(
            _selector,
            new FuzzyStateOptions
            {
                MultiSelect = _options.MultiSelect,
                PageSize = Math.Max(1, _options.PageSize),
            }
        );

        model.SetItems(items);

        using IApplication app = Application.Create(new SystemTimeProvider());
        app.Init(string.Empty);

        try
        {
            Window window = new() { Title = _options.Title, BorderStyle = LineStyle.None };

            // The matches fill the screen, the prompt sits under them, and the
            // status line is the last row.
            FuzzyRowList results = new(_options.MatchColor)
            {
                X = 0,
                Y = 0,
                Width = Dim.Fill(),
                Height = Dim.Fill(Dim.Absolute(2)),
            };
            Label prompt = new()
            {
                X = 0,
                Y = Pos.AnchorEnd(2),
                Width = Dim.Absolute(2),
                Height = Dim.Absolute(1),
                Text = "> ",
            };
            TextField query = new()
            {
                X = 2,
                Y = Pos.AnchorEnd(2),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
            };
            Label status = new()
            {
                X = 0,
                Y = Pos.AnchorEnd(),
                Width = Dim.Fill(),
                Height = Dim.Absolute(1),
            };

            window.Add(results);
            window.Add(prompt);
            window.Add(query);
            window.Add(status);

            // The list shows as many rows as fit above the prompt, so the model
            // is told how many rows to expose. The screen size can change while
            // the picker is up, so the page is recomputed when the window is
            // laid out again.
            void ApplyPageSize()
            {
                int rows = Math.Max(1, window.Frame.Height - 2);

                if (_options.PageSize > 0)
                {
                    rows = Math.Min(rows, _options.PageSize);
                }

                if (rows == model.PageSize)
                {
                    return;
                }

                model.SetPageSize(rows);
                UpdateRows(results, status, model);
            }

            window.FrameChanged += (_, _) => ApplyPageSize();
            window.SubViewsLaidOut += (_, _) => ApplyPageSize();

            query.ValueChanged += (_, e) =>
            {
                model.SetQuery(e.NewValue ?? string.Empty);
                UpdateRows(results, status, model);
            };

            // The keys are handled on the focused view: the text field consumes
            // Enter for itself, so a handler on the window alone would never see it.
            void OnKey(Key key)
            {
                if (Handle(key, model, query, results, status, window))
                {
                    // Keep the widget from also acting on the key: Tab would move
                    // the focus, Esc would close the window.
                    key.Handled = true;
                }
            }

            query.KeyDown += (_, key) => OnKey(key);
            window.KeyDown += (_, key) => OnKey(key);

            UpdateRows(results, status, model);
            query.SetFocus();

            Exception? failure = null;
            app.Run(
                window,
                exception =>
                {
                    failure = exception;
                    return true;
                }
            );

            if (failure is not null)
            {
                throw new InvalidOperationException("The picker failed.", failure);
            }

            return model.Accept();
        }
        finally
        {
            app.Dispose();
        }
    }

    /// <summary>
    /// Runs the picker and returns the selection, without blocking the calling thread.
    /// </summary>
    /// <param name="items">The candidates to choose from.</param>
    /// <param name="cancellationToken">Cancels the session.</param>
    public async Task<FuzzySelectionResult<T>> RunAsync(
        IReadOnlyList<T> items,
        CancellationToken cancellationToken = default
    ) => await Task.Run(() => Run(items), cancellationToken).ConfigureAwait(false);

    private bool Handle(
        Key key,
        FuzzySelectionState<T> model,
        TextField query,
        FuzzyRowList results,
        Label status,
        Window window
    )
    {
        FuzzyAction? action = _options.Keys.ActionFor(key);

        if (action is null)
        {
            return false;
        }

        switch (action)
        {
            case FuzzyAction.Accept:
                window.RequestStop();
                break;
            case FuzzyAction.Abort:
                model.Abort();
                window.RequestStop();
                break;
            case FuzzyAction.ClearQuery:
                query.Value = string.Empty;
                break;
            case FuzzyAction.DeleteWord:
                query.KillWordBackwards();
                break;
            case FuzzyAction.Toggle:
                model.ToggleSelection();
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.ToggleAll:
                model.ToggleAll();
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.Reverse:
                model.Reverse();
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.MoveUp:
                model.MoveCursor(-1);
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.MoveDown:
                model.MoveCursor(1);
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.PageUp:
                model.MoveCursor(-model.PageSize);
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.PageDown:
                model.MoveCursor(model.PageSize);
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.First:
                model.Cursor = 0;
                UpdateRows(results, status, model);
                break;
            case FuzzyAction.Last:
                model.Cursor = model.MatchCount - 1;
                UpdateRows(results, status, model);
                break;
        }

        return true;
    }

    private static void UpdateRows(FuzzyRowList results, Label status, FuzzySelectionState<T> model)
    {
        IReadOnlyList<FuzzyRow> rows = model.GetVisibleRows();

        int cursor =
            rows.Count > 0
                ? Math.Clamp(model.Cursor - model.FirstVisibleIndex, 0, rows.Count - 1)
                : -1;

        results.SetRows(rows, cursor);

        status.Text = model.IsMultiSelect
            ? $"{model.MatchCount}/{model.TotalCount} ({model.SelectedCount})"
            : $"{model.MatchCount}/{model.TotalCount}";
    }
}
