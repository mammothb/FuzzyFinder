namespace FuzzyFinder;

/// <summary>
/// Options controlling how a candidate is matched and ranked.
/// </summary>
public sealed record FuzzyOptions
{
    /// <summary>How case is handled. Defaults to <see cref="CaseMode.Smart"/>.</summary>
    public CaseMode Case { get; init; } = CaseMode.Smart;

    /// <summary>The matching mode. Defaults to <see cref="FuzzyMode.Fuzzy"/>.</summary>
    public FuzzyMode Mode { get; init; } = FuzzyMode.Fuzzy;

    /// <summary>
    /// The boundary scheme, which decides which characters count as word boundaries.
    /// Defaults to <see cref="BoundaryScheme.Default"/>.
    /// </summary>
    public BoundaryScheme Scheme { get; init; } = BoundaryScheme.Default;

    /// <summary>
    /// Criteria used to order candidates with equal scores, most significant first.
    /// The candidate's position in the input is always the final tie-break.
    /// </summary>
    public IReadOnlyList<RankCriterion> Tiebreaks { get; init; } =
    [RankCriterion.Score, RankCriterion.Begin, RankCriterion.End];
}
