using System.Text;

namespace FuzzyFinder;

/// <summary>
/// Matches and ranks candidates against a query.
/// </summary>
/// <typeparam name="T">The candidate type.</typeparam>
public sealed class FuzzyRanker<T>
{
    private readonly Func<T, string> _selector;
    private readonly FuzzyOptions _options;
    private readonly RankCriterion[] _criteria;
    private CancellationTokenSource? _current;

    /// <summary>
    /// Creates a ranker.
    /// </summary>
    /// <param name="selector">Returns the text to match for a candidate.</param>
    /// <param name="options">Matching and ranking options, or <see langword="null"/> for the defaults.</param>
    public FuzzyRanker(Func<T, string> selector, FuzzyOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(selector);

        _selector = selector;
        _options = options ?? new FuzzyOptions();
        _criteria = [.. _options.Tiebreaks];
    }

    /// <summary>
    /// Ranks the candidates against a query, the best match last.
    /// </summary>
    /// <param name="items">The candidates to rank.</param>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">Cancels the ranking.</param>
    /// <remarks>
    /// Only candidates that match are returned. Candidates with equal scores are
    /// ordered by the tie-break criteria, with the position in <paramref name="items"/>
    /// as the final tie-break, so the order is total and stable.
    /// <para>
    /// The list is reversed: the better match ends up nearer the end, so the last
    /// entry is the best one.
    /// </para>
    /// <para>
    /// A ranker runs one ranking at a time: starting a new ranking cancels the one in
    /// flight, so a stale result can never be published by mistake.
    /// </para>
    /// </remarks>
    public IReadOnlyList<RankedItem<T>> Rank(
        IReadOnlyList<T> items,
        string query,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(query);

        CancellationTokenSource source = StartRanking(cancellationToken);

        try
        {
            RankedItem<T>?[] matches = new RankedItem<T>?[items.Count];
            int[] lengths = new int[items.Count];
            int[] pathNames = new int[items.Count];

            MatchOptions resolved = MatchOptions.Resolve(_options, query);
            Rune[] pattern = Pattern(query, resolved.CaseSensitive);

            Parallel.For(
                0,
                items.Count,
                new ParallelOptions
                {
                    CancellationToken = source.Token,
                    MaxDegreeOfParallelism = Environment.ProcessorCount,
                },
                index =>
                {
                    string text = _selector(items[index]);
                    RuneText subject = new(text);

                    lengths[index] = subject.Length;
                    pathNames[index] = PathNameOffset(text);

                    MatchResult result = FuzzyMatch.Match(
                        subject,
                        pattern,
                        resolved.CaseSensitive,
                        resolved.BonusTable
                    );

                    if (result.IsMatch)
                    {
                        matches[index] = new RankedItem<T>(
                            items[index],
                            result.Score,
                            result.Start,
                            result.End,
                            result.Positions,
                            index
                        );
                    }
                }
            );

            return Order(matches, lengths, pathNames);
        }
        finally
        {
            CompleteRanking(source);
        }
    }

    /// <summary>
    /// Re-ranks a previous result set against an extended query.
    /// </summary>
    /// <param name="candidates">The previous results.</param>
    /// <param name="previousQuery">The query the previous results were ranked with.</param>
    /// <param name="query">The extended query.</param>
    /// <param name="cancellationToken">Cancels the ranking.</param>
    /// <remarks>
    /// Only the given candidates are considered, which is what makes an extended query
    /// cheap. That is sound because a query that extends another can only match a
    /// subset of what the shorter one matched; passing a query that does not extend
    /// <paramref name="previousQuery"/> throws.
    /// </remarks>
    public IReadOnlyList<RankedItem<T>> Rank(
        IReadOnlyList<RankedItem<T>> candidates,
        string previousQuery,
        string query,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(previousQuery);
        ArgumentNullException.ThrowIfNull(query);

        if (!query.StartsWith(previousQuery, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The query must extend the previous query to narrow the candidate set.",
                nameof(query)
            );
        }

        CancellationTokenSource source = StartRanking(cancellationToken);

        try
        {
            RankedItem<T>?[] matches = new RankedItem<T>?[candidates.Count];
            int[] lengths = new int[candidates.Count];
            int[] pathNames = new int[candidates.Count];

            MatchOptions resolved = MatchOptions.Resolve(_options, query);
            Rune[] pattern = Pattern(query, resolved.CaseSensitive);

            Parallel.For(
                0,
                candidates.Count,
                new ParallelOptions
                {
                    CancellationToken = source.Token,
                    MaxDegreeOfParallelism = Environment.ProcessorCount,
                },
                index =>
                {
                    RankedItem<T> candidate = candidates[index];
                    string text = _selector(candidate.Item);
                    RuneText subject = new(text);

                    lengths[index] = subject.Length;
                    pathNames[index] = PathNameOffset(text);

                    MatchResult result = FuzzyMatch.Match(
                        subject,
                        pattern,
                        resolved.CaseSensitive,
                        resolved.BonusTable
                    );

                    if (result.IsMatch)
                    {
                        matches[index] = new RankedItem<T>(
                            candidate.Item,
                            result.Score,
                            result.Start,
                            result.End,
                            result.Positions,
                            candidate.Index
                        );
                    }
                }
            );

            return Order(matches, lengths, pathNames);
        }
        finally
        {
            CompleteRanking(source);
        }
    }

    private RankedItem<T>[] Order(RankedItem<T>?[] matches, int[] lengths, int[] pathNames)
    {
        List<(RankedItem<T> Item, int[] Key)> keyed = new(matches.Length);

        for (int i = 0; i < matches.Length; i++)
        {
            if (matches[i] is { } match)
            {
                keyed.Add((match, Key(match, lengths[i], pathNames[i])));
            }
        }

        keyed.Sort(
            static (left, right) =>
            {
                int[] a = left.Key;
                int[] b = right.Key;

                for (int i = 0; i < a.Length; i++)
                {
                    int comparison = a[i].CompareTo(b[i]);

                    if (comparison != 0)
                    {
                        return comparison;
                    }
                }

                return 0;
            }
        );

        RankedItem<T>[] ordered = new RankedItem<T>[keyed.Count];

        for (int i = 0; i < keyed.Count; i++)
        {
            ordered[i] = keyed[i].Item;
        }

        // The list is reversed, so the best match is the last one.
        Array.Reverse(ordered);

        return ordered;
    }

    /// <summary>
    /// Builds the sort key: one slot per tie-break criterion, then the candidate's
    /// position in the input as the final tie-break.
    /// </summary>
    private int[] Key(RankedItem<T> item, int length, int pathName)
    {
        int[] key = new int[_criteria.Length + 1];

        for (int slot = 0; slot < _criteria.Length; slot++)
        {
            key[slot] = _criteria[slot] switch
            {
                RankCriterion.Score => -item.Score,
                RankCriterion.NegScore => item.Score,
                RankCriterion.Begin => item.Start,
                RankCriterion.NegBegin => -item.Start,
                RankCriterion.End => item.End,
                RankCriterion.NegEnd => -item.End,
                RankCriterion.Length => length,
                RankCriterion.NegLength => -length,
                RankCriterion.Index => item.Index,
                RankCriterion.NegIndex => -item.Index,
                RankCriterion.PathName => pathName - item.Start,
                RankCriterion.NegPathName => item.Start - pathName,
                _ => 0,
            };
        }

        key[^1] = item.Index;

        return key;
    }

    private static Rune[] Pattern(string query, bool caseSensitive)
    {
        RuneText pattern = new(query);

        return caseSensitive ? pattern.Runes : pattern.Lowered();
    }

    /// <summary>
    /// The offset of the first character after the last path separator, or zero when
    /// there is none.
    /// </summary>
    private static int PathNameOffset(string text)
    {
        for (int i = text.Length - 1; i >= 0; i--)
        {
            if (text[i] is '/' or '\\')
            {
                return i + 1;
            }
        }

        return 0;
    }

    private CancellationTokenSource StartRanking(CancellationToken cancellationToken)
    {
        CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );

        CancellationTokenSource? previous = Interlocked.Exchange(ref _current, source);
        previous?.Cancel();
        previous?.Dispose();

        return source;
    }

    private void CompleteRanking(CancellationTokenSource source)
    {
        Interlocked.CompareExchange(ref _current, null, source);
        source.Dispose();
    }
}
