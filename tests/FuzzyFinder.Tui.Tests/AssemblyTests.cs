using System.Reflection;

namespace FuzzyFinder.Tui.Tests;

/// <summary>
/// Smoke tests for the TUI assembly. Real TUI model tests land with the
/// TUI milestone; these keep the packaging contract honest.
/// </summary>
public class AssemblyTests
{
    [Fact]
    public void TuiAssembly_Loads_UnderExpectedName()
    {
        Assembly assembly = Assembly.Load("FuzzyFinder.Tui");

        assembly.GetName().Name.ShouldBe("FuzzyFinder.Tui");
    }
}
