using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using TGAttribute = Terminal.Gui.Drawing.Attribute;

namespace FuzzyFinder.Tui;

/// <summary>
/// Draws the matches: one row per candidate, with the characters that matched
/// the query in a colour of their own.
/// </summary>
internal sealed class FuzzyRowList : View
{
    private readonly Color _matchColor;
    private IReadOnlyList<FuzzyRow> _rows = [];
    private int _cursor = -1;

    public FuzzyRowList(Color matchColor)
    {
        _matchColor = matchColor;
        CanFocus = false;
    }

    /// <summary>
    /// Sets the rows to draw and the row the cursor is on.
    /// </summary>
    /// <param name="rows">The rows to draw.</param>
    /// <param name="cursor">The index of the cursor row, or -1 when there is none.</param>
    public void SetRows(IReadOnlyList<FuzzyRow> rows, int cursor)
    {
        _rows = rows;
        _cursor = cursor;
        SetNeedsDraw();
    }

    /// <inheritdoc />
    protected override bool OnDrawingContent(DrawContext? context)
    {
        int count = Math.Min(_rows.Count, Viewport.Height);
        int offset = Math.Max(0, Viewport.Height - count);
        for (int i = 0; i < count; i++)
        {
            int screenRow = offset + count - 1 - i;
            DrawRow(screenRow, _rows[i], isCursor: i == _cursor);
        }

        return true;
    }

    private void DrawRow(int row, FuzzyRow item, bool isCursor)
    {
        bool selected = isCursor;
        TGAttribute rowAttribute = GetAttributeForRole(
            selected ? VisualRole.Active : VisualRole.Normal
        );

        if (selected)
        {
            // The row the cursor is on gets the background of the active role.
            SetAttribute(rowAttribute);
            Move(0, row);
            AddStr(new string(' ', Viewport.Width));
        }

        TGAttribute mark = new(_matchColor, rowAttribute.Background, rowAttribute.Style);
        int position = 0;

        foreach (HighlightRange range in item.Highlights)
        {
            if (range.Start > position)
            {
                Move(position, row);
                SetAttribute(rowAttribute);
                AddStr(item.Text[position..range.Start]);
            }

            Move(range.Start, row);
            SetAttribute(mark);
            AddStr(item.Text[range.Start..(range.Start + range.Length)]);

            position = range.Start + range.Length;
        }

        if (position < item.Text.Length)
        {
            Move(position, row);
            SetAttribute(rowAttribute);
            AddStr(item.Text[position..]);
        }
    }
}
