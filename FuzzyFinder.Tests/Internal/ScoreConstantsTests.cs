using FuzzyFinder.Internal;

namespace FuzzyFinder.Tests.Internal;

/// <summary>
/// Pins the scoring constants to fixed values. If these drift, every score changes.
/// </summary>
public class ScoreConstantsTests
{
    [Fact]
    public void Constants_MatchExpectedValues()
    {
        ScoreConstants.Match.ShouldBe(16);
        ScoreConstants.GapStart.ShouldBe(-3);
        ScoreConstants.GapExtension.ShouldBe(-1);
        ScoreConstants.Boundary.ShouldBe(8);
        ScoreConstants.NonWord.ShouldBe(8);
        ScoreConstants.Camel123.ShouldBe(7);
        ScoreConstants.Consecutive.ShouldBe(4);
        ScoreConstants.FirstCharMultiplier.ShouldBe(2);
    }

    [Fact]
    public void DerivedConstants_FollowTheirFormulas()
    {
        ScoreConstants.Camel123.ShouldBe(ScoreConstants.Boundary + ScoreConstants.GapExtension);
        ScoreConstants.Consecutive.ShouldBe(
            -(ScoreConstants.GapStart + ScoreConstants.GapExtension)
        );
    }
}
