using FuzzyFinder.Tui;

namespace FuzzyFinder.Tests.Tui;

/// <summary>
/// The selection model: ranking, cursor, selection and the rows it exposes.
/// </summary>
public class FuzzySelectionStateTests
{
    [Fact]
    public void SetItems_RanksEveryCandidate_ForAnEmptyQuery()
    {
        FuzzySelectionState<string> model = new(item => item);

        model.SetItems(["foo", "bar"]);

        model.MatchCount.ShouldBe(2);
        model.Query.ShouldBe(string.Empty);
    }

    [Fact]
    public void SetQuery_NarrowsTheMatches()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "foobar"]);

        model.SetQuery("foo");

        model.MatchCount.ShouldBe(2);
    }

    [Fact]
    public void Cursor_StaysWithinTheMatches()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "foobar"]);
        model.SetQuery("foo");

        model.Cursor = 99;
        model.Cursor.ShouldBe(1);

        model.Cursor = -5;
        model.Cursor.ShouldBe(0);
    }

    [Fact]
    public void MoveCursor_MovesByTheGivenAmount()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "foobar"]);

        // The cursor starts on the last item.
        model.Cursor.ShouldBe(2);

        model.MoveCursor(-1);
        model.Cursor.ShouldBe(1);

        model.MoveCursor(-2);
        model.Cursor.ShouldBe(0);

        model.MoveCursor(-1);
        model.Cursor.ShouldBe(0);
    }

    [Fact]
    public void Accept_ReturnsTheCursorRow_InSingleSelectMode()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "foobar"]);

        // The cursor starts on the last match, which is the best one.
        model.Current!.Item.ShouldBe("foo");

        model.MoveCursor(-1);
        FuzzySelectionResult<string> result = model.Accept();

        result.IsAborted.ShouldBeFalse();
        result.Selections.Count.ShouldBe(1);
        result.Selections[0].Item.ShouldBe("bar");
    }

    [Fact]
    public void Accept_ReturnsTheSelectedRows_InMultiSelectMode()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { MultiSelect = true }
        );
        model.SetItems(["foo", "bar", "foobar"]);

        model.ToggleSelection();
        model.MoveCursor(-2);
        model.ToggleSelection();

        FuzzySelectionResult<string> result = model.Accept();

        result.Selections.Count.ShouldBe(2);
        result.Selections.Select(item => item.Item).ShouldBe(["foo", "foobar"]);
    }

    [Fact]
    public void Accept_ReturnsNothing_WhenNothingWasSelected_InMultiSelectMode()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { MultiSelect = true }
        );
        model.SetItems(["foo", "bar"]);

        model.Accept().Selections.ShouldBeEmpty();
    }

    [Fact]
    public void Abort_MakesAcceptReportAnAbort()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo"]);

        model.Abort();
        FuzzySelectionResult<string> result = model.Accept();

        result.IsAborted.ShouldBeTrue();
        result.Selections.ShouldBeEmpty();
    }

    [Fact]
    public void SetPageSize_ChangesHowManyRowsAreExposed()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "baz"]);

        model.PageSize.ShouldBe(20);

        model.SetPageSize(2);

        model.PageSize.ShouldBe(2);
        model.GetVisibleRows().Count.ShouldBe(2);
    }

    [Fact]
    public void Counts_ReportTheMatchesTheCandidatesAndTheSelection()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { MultiSelect = true }
        );
        model.SetItems(["foo", "bar", "baz"]);

        model.TotalCount.ShouldBe(3);
        model.MatchCount.ShouldBe(3);
        model.SelectedCount.ShouldBe(0);
        model.IsMultiSelect.ShouldBeTrue();

        model.SetQuery("ba");
        model.MatchCount.ShouldBe(2);

        model.ToggleSelection();
        model.SelectedCount.ShouldBe(1);
    }

    [Fact]
    public void ToggleSelection_TogglesTheCurrentRow()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { MultiSelect = true }
        );
        model.SetItems(["foo", "bar"]);

        model.ToggleSelection();
        model.Accept().Selections.Count.ShouldBe(1);

        model.ToggleSelection();
        model.Accept().Selections.ShouldBeEmpty();
    }

    [Fact]
    public void ToggleAll_SelectsEveryMatch_ThenClearsThem()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { MultiSelect = true }
        );
        model.SetItems(["foo", "bar"]);

        model.ToggleAll();
        model.Accept().Selections.Count.ShouldBe(2);

        model.ToggleAll();
        model.Accept().Selections.ShouldBeEmpty();
    }

    [Fact]
    public void SetQuery_KeepsTheCursorOnTheSameItem_WhenItStillMatches()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["aaa", "foobar", "bbb"]);

        model.MoveCursor(-1);
        model.Current!.Item.ShouldBe("foobar");

        model.SetQuery("foo");

        model.MatchCount.ShouldBe(1);
        model.Current!.Item.ShouldBe("foobar");
    }

    [Fact]
    public void GetVisibleRows_ReturnsAPage_FollowingTheCursor()
    {
        FuzzySelectionState<string> model = new(
            item => item,
            new FuzzyStateOptions { PageSize = 2 }
        );
        model.SetItems(["a", "b", "c", "d", "e"]);

        model.GetVisibleRows().Count.ShouldBe(2);

        // The page follows the cursor, which starts on the last item.
        model.FirstVisibleIndex.ShouldBe(3);

        model.MoveCursor(-4);
        model.GetVisibleRows().Count.ShouldBe(2);
        model.FirstVisibleIndex.ShouldBe(0);
    }

    [Fact]
    public void SetItems_PutsTheCursorOnTheLastRow()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foo", "bar", "baz"]);

        model.MatchCount.ShouldBe(3);
        model.Cursor.ShouldBe(model.MatchCount - 1);

        // The cursor sits on the last row of the list, the one nearest the input.
        model.Current!.Item.ShouldBe(model.GetVisibleRows()[^1].Text);
    }

    [Fact]
    public void GetVisibleRows_ListsTheBestMatchLast()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["afoo", "foo"]);
        model.SetQuery("foo");

        IReadOnlyList<FuzzyRow> rows = model.GetVisibleRows();

        rows[0].Text.ShouldBe("afoo");
        rows[^1].Text.ShouldBe("foo");
    }

    [Fact]
    public void GetVisibleRows_MergesConsecutiveMatchesIntoRanges()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["foobar"]);

        model.SetQuery("foo");

        IReadOnlyList<FuzzyRow> rows = model.GetVisibleRows();
        rows.Count.ShouldBe(1);
        rows[0].Highlights.ShouldBe([new HighlightRange(0, 3)]);
    }

    [Fact]
    public void GetVisibleRows_SplitsSeparatedMatchesIntoRanges()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["f_o_bar"]);

        model.SetQuery("fb");

        IReadOnlyList<FuzzyRow> rows = model.GetVisibleRows();
        rows[0].Highlights.ShouldBe([new HighlightRange(0, 1), new HighlightRange(4, 1)]);
    }

    [Fact]
    public void Reverse_ReversesTheOrderOfTheCandidates()
    {
        FuzzySelectionState<string> model = new(item => item);
        model.SetItems(["aaa", "bbb"]);

        model.IsReversed.ShouldBeFalse();
        model.Reverse();
        model.IsReversed.ShouldBeTrue();
    }
}
