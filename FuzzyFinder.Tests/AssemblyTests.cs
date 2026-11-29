using System.Reflection;

namespace FuzzyFinder.Tests;

/// <summary>
/// Smoke tests for the core assembly. Real matcher tests land with the
/// fuzzy matcher milestone; these keep the packaging contract honest.
/// </summary>
public class AssemblyTests
{
    [Fact]
    public void CoreAssembly_Loads_UnderExpectedName()
    {
        Assembly assembly = Assembly.Load("FuzzyFinder");

        assembly.GetName().Name.ShouldBe("FuzzyFinder");
    }
}
