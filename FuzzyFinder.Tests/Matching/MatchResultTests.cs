namespace FuzzyFinder.Tests;

/// <summary>
/// Behaviour of <see cref="MatchResult"/>.
/// </summary>
public class MatchResultTests
{
    [Fact]
    public void MatchResult_ComparesPositionsByValue()
    {
        MatchResult left = new()
        {
            IsMatch = true,
            Score = 42,
            Start = 0,
            End = 3,
            Positions = new[] { 0, 1, 2 },
        };
        MatchResult right = new()
        {
            IsMatch = true,
            Score = 42,
            Start = 0,
            End = 3,
            Positions = new[] { 0, 1, 2 },
        };

        left.ShouldBe(right);
        (left == right).ShouldBeTrue();
    }

    [Fact]
    public void MatchResult_WithDifferentPositions_IsNotEqual()
    {
        MatchResult left = new() { IsMatch = true, Positions = new[] { 0, 1 } };
        MatchResult right = new() { IsMatch = true, Positions = new[] { 0, 2 } };

        left.ShouldNotBe(right);
    }

    [Fact]
    public void MatchResult_NoMatch_IsNotAMatch()
    {
        MatchResult.NoMatch.IsMatch.ShouldBeFalse();
        MatchResult.NoMatch.Start.ShouldBe(-1);
        MatchResult.NoMatch.End.ShouldBe(-1);
        MatchResult.NoMatch.Positions.ShouldBeEmpty();
    }

    [Fact]
    public void MatchResult_Empty_MatchesAtTheStart()
    {
        MatchResult.Empty.IsMatch.ShouldBeTrue();
        MatchResult.Empty.Score.ShouldBe(0);
        MatchResult.Empty.Start.ShouldBe(0);
        MatchResult.Empty.End.ShouldBe(0);
        MatchResult.Empty.Positions.ShouldBeEmpty();
    }
}
