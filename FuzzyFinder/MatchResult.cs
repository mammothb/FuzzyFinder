namespace FuzzyFinder;

/// <summary>
/// The outcome of matching a pattern against a text.
/// </summary>
/// <remarks>
/// <see cref="Positions"/> holds the indices of the matched characters in the original
/// text, in ascending order — use them to highlight the match. Equality compares the
/// positions element-wise, not by reference.
/// </remarks>
public readonly record struct MatchResult
{
    /// <summary>Whether the pattern matched.</summary>
    public bool IsMatch { get; init; }

    /// <summary>The match score. Higher is better.</summary>
    public int Score { get; init; }

    /// <summary>Index of the first matched character, or -1 when there is no match.</summary>
    public int Start { get; init; }

    /// <summary>Index after the last matched character, or -1 when there is no match.</summary>
    public int End { get; init; }

    /// <summary>Indices of the matched characters, in ascending order.</summary>
    public IReadOnlyList<int> Positions { get; init; }

    /// <summary>A result representing a failed match.</summary>
    public static MatchResult NoMatch { get; } =
        new()
        {
            IsMatch = false,
            Score = 0,
            Start = -1,
            End = -1,
            Positions = [],
        };

    /// <summary>A result representing an empty pattern, which matches at the start.</summary>
    public static MatchResult Empty { get; } =
        new()
        {
            IsMatch = true,
            Score = 0,
            Start = 0,
            End = 0,
            Positions = [],
        };

    /// <inheritdoc />
    public bool Equals(MatchResult other) =>
        IsMatch == other.IsMatch
        && Score == other.Score
        && Start == other.Start
        && End == other.End
        && PositionsEqual(Positions, other.Positions);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = new();
        hash.Add(IsMatch);
        hash.Add(Score);
        hash.Add(Start);
        hash.Add(End);

        if (Positions is not null)
        {
            foreach (int position in Positions)
            {
                hash.Add(position);
            }
        }

        return hash.ToHashCode();
    }

    private static bool PositionsEqual(IReadOnlyList<int>? left, IReadOnlyList<int>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null || left.Count != right.Count)
        {
            return false;
        }

        for (int i = 0; i < left.Count; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }
}
