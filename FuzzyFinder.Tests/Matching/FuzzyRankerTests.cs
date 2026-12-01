namespace FuzzyFinder.Tests;

/// <summary>
/// Ranking: order, tie-breaks, stability, incremental re-ranking and cancellation.
/// </summary>
public class FuzzyRankerTests
{
    [Fact]
    public void Rank_KeepsOnlyMatchingCandidates()
    {
        FuzzyRanker<string> ranker = new(item => item);

        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["foo", "bar", "foobar"],
            "foo",
            TestContext.Current.CancellationToken
        );

        ranked.Select(item => item.Item).ShouldBe(["foobar", "foo"]);
    }

    [Fact]
    public void Rank_OrdersByScore()
    {
        FuzzyRanker<string> ranker = new(item => item);

        // "afoo" matches "foo" without a word boundary in front of it, so it scores
        // lower than "foo" does.
        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["afoo", "foo"],
            "foo",
            TestContext.Current.CancellationToken
        );

        ranked[^1].Item.ShouldBe("foo");
        ranked[^1].Score.ShouldBeGreaterThan(ranked[0].Score);
    }

    [Fact]
    public void Rank_BreaksTiesByMatchStart()
    {
        FuzzyRanker<string> ranker = new(item => item);

        // Both match "ab" with the same score; the earlier match starts first.
        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["xab", "ab"],
            "ab",
            TestContext.Current.CancellationToken
        );

        ranked[^1].Item.ShouldBe("ab");
        ranked[^1].Start.ShouldBe(0);
    }

    [Fact]
    public void Rank_ReversesTheInputOrder_WhenEverythingIsEqual()
    {
        FuzzyRanker<string> ranker = new(item => item);

        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["foo", "foo", "foo"],
            "foo",
            TestContext.Current.CancellationToken
        );

        ranked.Select(item => item.Index).ShouldBe([2, 1, 0]);
    }

    [Fact]
    public void Rank_ReportsThePositionInTheInput()
    {
        FuzzyRanker<string> ranker = new(item => item);

        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["a", "b", "foo"],
            "foo",
            TestContext.Current.CancellationToken
        );

        ranked[0].Index.ShouldBe(2);
    }

    [Fact]
    public void RankExtended_ProducesTheSameOrderAsAFullRank()
    {
        FuzzyRanker<string> ranker = new(item => item);
        string[] items = ["foo", "bar", "foobar", "baz"];

        IReadOnlyList<RankedItem<string>> full = ranker.Rank(
            items,
            "foo",
            TestContext.Current.CancellationToken
        );
        IReadOnlyList<RankedItem<string>> narrow = ranker.Rank(
            full,
            "foo",
            "foob",
            TestContext.Current.CancellationToken
        );
        IReadOnlyList<RankedItem<string>> expected = ranker.Rank(
            items,
            "foob",
            TestContext.Current.CancellationToken
        );

        narrow.Select(item => item.Item).ShouldBe(expected.Select(item => item.Item));
        narrow.Select(item => item.Score).ShouldBe(expected.Select(item => item.Score));
    }

    [Fact]
    public void RankExtended_RejectsAQueryThatDoesNotExtendThePreviousOne()
    {
        FuzzyRanker<string> ranker = new(item => item);
        IReadOnlyList<RankedItem<string>> full = ranker.Rank(
            ["foo", "bar"],
            "foo",
            TestContext.Current.CancellationToken
        );

        Should.Throw<ArgumentException>(() => ranker.Rank(full, "foo", "bar"));
    }

    [Fact]
    public void Rank_HonoursCancellation()
    {
        FuzzyRanker<string> ranker = new(item => item);
        using CancellationTokenSource source = new();
        source.Cancel();

        Should.Throw<OperationCanceledException>(() =>
            ranker.Rank(["foo", "bar"], "foo", source.Token)
        );
    }

    [Fact]
    public void Rank_CancelsTheRankingInFlightWhenANewOneStarts()
    {
        using ManualResetEventSlim entered = new(false);
        using ManualResetEventSlim release = new(false);
        int calls = 0;

        FuzzyRanker<string> ranker = new(item =>
        {
            // Only the first candidate blocks, so the second ranking can proceed.
            if (Interlocked.Increment(ref calls) == 1)
            {
                entered.Set();
                release.Wait(TestContext.Current.CancellationToken);
            }

            return item;
        });

        Task<IReadOnlyList<RankedItem<string>>> first = Task.Run(() =>
            ranker.Rank(["a"], "a", TestContext.Current.CancellationToken)
        );

        entered.Wait(TestContext.Current.CancellationToken);

        // The second ranking cancels the one in flight.
        ranker.Rank(["b"], "b", TestContext.Current.CancellationToken).ShouldHaveSingleItem();

        release.Set();

        Should.Throw<OperationCanceledException>(async () => await first);
    }

    [Fact]
    public void Rank_UsesTheConfiguredTieBreakCriteria()
    {
        FuzzyRanker<string> ranker = new(
            item => item,
            new FuzzyOptions { Tiebreaks = [RankCriterion.Length, RankCriterion.Begin] }
        );

        // Same score, different lengths: the shorter text wins.
        IReadOnlyList<RankedItem<string>> ranked = ranker.Rank(
            ["a-foo-b", "foo"],
            "foo",
            TestContext.Current.CancellationToken
        );

        ranked[^1].Item.ShouldBe("foo");
    }
}
