using System.Text.Json;

namespace ApexPost.UnitTests.Api;

/// <summary>
/// SEC-01 (Week 6): the packages this test host resolves must not include a version affected by a known advisory.
/// NuGet's audit already fails the restore for a vulnerable package; this test keeps the fix even if someone turns the
/// audit off or lowers it to a warning. The deps.json file lists every package the host actually loaded, direct and
/// transitive.
/// </summary>
public sealed class DependencySecurityTests
{
    // Package, first patched version, advisory.
    public static TheoryData<string, string, string> PatchedPackages => new()
    {
        { "Microsoft.Bcl.Cryptography", "10.0.16", "CVE-2026-128145 / GHSA-jhxf-6qff-p2jg" },
        { "Microsoft.Extensions.Validation", "10.0.16", "CVE-2026-136568 / GHSA-rqwp-67g9-2w53" },
    };

    [Theory]
    [MemberData(nameof(PatchedPackages))]
    public void ResolvedPackages_KnownAdvisory_UsePatchedVersion(string package, string patched, string advisory)
    {
        // Arrange
        var depsFile = Directory.GetFiles(AppContext.BaseDirectory, "ApexPost.UnitTests.deps.json").Single();
        using var deps = JsonDocument.Parse(File.ReadAllText(depsFile));

        // Act
        var resolved = deps.RootElement.GetProperty("libraries").EnumerateObject()
            .Select(library => library.Name.Split('/'))
            .Where(parts => string.Equals(parts[0], package, StringComparison.OrdinalIgnoreCase))
            .Select(parts => Version.Parse(parts[1]))
            .ToList();

        // Assert
        Assert.NotEmpty(resolved);
        Assert.All(resolved, version => Assert.True(
            version >= Version.Parse(patched),
            $"{package} {version} is affected by {advisory}. Use {patched} or later."));
    }
}
