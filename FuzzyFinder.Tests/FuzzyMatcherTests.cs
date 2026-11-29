namespace FuzzyFinder.Tests;

/// <summary>
/// Behaviour of <see cref="FuzzyMatcher"/>.
/// </summary>
public class FuzzyMatcherTests
{
    [Theory]
    [InlineData("fooBarbaz", "oBz", true)]
    [InlineData("fooBarbaz", "foobar", true)]
    [InlineData("fooBarbaz", "fooBarbazz", false)]
    [InlineData("fooBarbaz", "zzz", false)]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "acb", false)]
    [InlineData("", "", true)]
    [InlineData("abc", "", true)]
    [InlineData("", "a", false)]
    public void IsMatch_ChecksSubsequence(string text, string pattern, bool expected)
    {
        FuzzyMatcher.IsMatch(text, pattern).ShouldBe(expected);
    }

    [Fact]
    public void IsMatch_IsCaseInsensitiveByDefault()
    {
        FuzzyMatcher.IsMatch("fooBarbaz", "obz").ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_IsCaseSensitiveWhenRespected()
    {
        // "fooBarbaz" has no uppercase 'O', so the pattern cannot match.
        FuzzyMatcher
            .IsMatch("fooBarbaz", "OBZ", new FuzzyOptions { Case = CaseMode.Respect })
            .ShouldBeFalse();
    }

    [Fact]
    public void IsMatch_IsCaseInsensitiveWhenIgnored()
    {
        FuzzyMatcher
            .IsMatch("fooBarbaz", "OBZ", new FuzzyOptions { Case = CaseMode.Ignore })
            .ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_SmartCase_RequiresAnUppercaseCharacterInThePattern()
    {
        // Lowercase pattern: case-insensitive, so "OB" matches.
        FuzzyMatcher.IsMatch("foobar", "ob").ShouldBeTrue();

        // Uppercase pattern: case-sensitive, so "OB" does not match "foobar".
        FuzzyMatcher.IsMatch("foobar", "OB").ShouldBeFalse();

        // Uppercase pattern against text that does contain the uppercase characters.
        FuzzyMatcher.IsMatch("fooBarbaz", "oBz").ShouldBeTrue();
    }

    [Fact]
    public void IsMatch_RejectsModesThatAreNotImplemented()
    {
        NotSupportedException exception = Should.Throw<NotSupportedException>(() =>
            FuzzyMatcher.IsMatch("foo", "foo", new FuzzyOptions { Mode = FuzzyMode.Exact })
        );

        exception.Message.ShouldContain(nameof(FuzzyMode.Exact));
    }

    [Fact]
    public void Match_ValidatesArguments()
    {
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.Match(null!, "f"));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.Match("foo", null!));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.IsMatch(null!, "f"));
        Should.Throw<ArgumentNullException>(() => FuzzyMatcher.IsMatch("foo", null!));
    }

    [Fact]
    public void Match_FindsEveryMatchThatAnIndependentSubsequenceCheckFinds()
    {
        foreach ((string text, string pattern) in GeneratedCorpus())
        {
            bool expected = IsSubsequence(text, pattern);

            FuzzyMatcher
                .Match(text, pattern)
                .IsMatch.ShouldBe(expected, $"text: '{text}', pattern: '{pattern}'");
        }
    }

    [Fact]
    public void Match_PositionsSatisfyTheInvariants_ForGeneratedInput()
    {
        foreach ((string text, string pattern) in GeneratedCorpus())
        {
            MatchResult result = FuzzyMatcher.Match(text, pattern);

            if (!result.IsMatch)
            {
                result.Positions.ShouldBeEmpty();
                continue;
            }

            result.Positions.Count.ShouldBe(pattern.Length);
            result.Start.ShouldBe(result.Positions[0]);
            result.End.ShouldBe(result.Positions[^1] + 1);

            for (int i = 0; i < pattern.Length; i++)
            {
                int position = result.Positions[i];

                char.ToLowerInvariant(text[position]).ShouldBe(char.ToLowerInvariant(pattern[i]));

                if (i > 0)
                {
                    position.ShouldBeGreaterThan(result.Positions[i - 1]);
                }
            }
        }
    }

    private static (string Text, string Pattern)[] GeneratedCorpus()
    {
        const int Size = 500;
        Random random = new(20261129);
        (string, string)[] corpus = new (string, string)[Size];

        for (int i = 0; i < Size; i++)
        {
            corpus[i] = (RandomText(random), RandomPattern(random));
        }

        return corpus;
    }

    private static string RandomText(Random random)
    {
        const string alphabet = "abcdeXYZ._-/ 0123";
        int length = random.Next(0, 32);
        char[] characters = new char[length];

        for (int i = 0; i < length; i++)
        {
            characters[i] = alphabet[random.Next(alphabet.Length)];
        }

        return new string(characters);
    }

    private static string RandomPattern(Random random)
    {
        const string alphabet = "abcxyz0123._-";
        int length = random.Next(1, 5);
        char[] characters = new char[length];

        for (int i = 0; i < length; i++)
        {
            characters[i] = alphabet[random.Next(alphabet.Length)];
        }

        return new string(characters);
    }

    private static bool IsSubsequence(string text, string pattern)
    {
        int index = 0;

        foreach (char c in pattern)
        {
            char target = char.ToLowerInvariant(c);
            bool found = false;

            while (index < text.Length)
            {
                char candidate = char.ToLowerInvariant(text[index++]);

                if (candidate == target)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return false;
            }
        }

        return true;
    }
}
