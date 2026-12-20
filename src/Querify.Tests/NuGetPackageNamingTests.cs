using Querify.Services.Packages;
using Xunit;

namespace Querify.Tests;

public sealed class NuGetPackageNamingTests
{
    [Theory]
    [InlineData("Newtonsoft.Json")]
    [InlineData("My-Pkg_1")]
    public void IsValidId_AcceptsPackageIds(string id) => Assert.True(NuGetPackageNaming.IsValidId(id));

    [Theory]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("")]
    public void IsValidId_RefusesPathsAndEmpty(string id) => Assert.False(NuGetPackageNaming.IsValidId(id));

    [Theory]
    [InlineData("1.0", "1.0.0")]
    [InlineData("1.0.0.0", "1.0.0")]
    [InlineData("1.2.3.4", "1.2.3.4")]
    [InlineData(" 2.1.0 ", "2.1.0")]
    public void Normalize_CompletesOrTrimsParts(string version, string expected)
        => Assert.Equal(expected, NuGetPackageNaming.Normalize(version));

    [Theory]
    [InlineData("1.0.0-Beta", "1.0.0-beta")]
    [InlineData("1.0-RC.1", "1.0.0-rc.1")]
    public void Normalize_LowersCaseAndKeepsPrerelease(string version, string expected)
        => Assert.Equal(expected, NuGetPackageNaming.Normalize(version));

    [Theory]
    [InlineData("abc")]
    [InlineData("1.2.3.4.5")]
    [InlineData("1.0.0-beta_1")]
    [InlineData("1.0.0-beta..1")]
    public void Normalize_InvalidVersion_Throws(string version)
        => Assert.Throws<FormatException>(() => NuGetPackageNaming.Normalize(version));

    [Fact]
    public void Compare_ReleaseBeatsPrereleaseOfSameNumbers()
    {
        Assert.True(NuGetPackageNaming.Compare("1.0.0", "1.0.0-beta") > 0);
        Assert.True(NuGetPackageNaming.Compare("1.0.0-beta", "1.0.0") < 0);
    }

    [Fact]
    public void Compare_IsNumericNotTextual() => Assert.True(NuGetPackageNaming.Compare("1.10.0", "1.9.0") > 0);

    [Fact]
    public void Compare_MissingPartsCountAsZero() => Assert.Equal(0, NuGetPackageNaming.Compare("1.0", "1.0.0"));

    [Fact]
    public void GetHighest_Empty_IsNull() => Assert.Null(NuGetPackageNaming.GetHighest([]));

    [Fact]
    public void GetHighest_ReturnsHighest()
        => Assert.Equal("1.10.0", NuGetPackageNaming.GetHighest(["1.9.0", "1.10.0", "1.10.0-beta", "1.0.0"]));

    [Theory]
    [InlineData("[1.0, 2.0)", "1.0")]
    [InlineData("1.0", "1.0")]
    [InlineData("(, 2.0]", null)]
    [InlineData("", null)]
    public void GetMinimum_ReturnsLowerBound(string range, string? expected)
        => Assert.Equal(expected, NuGetPackageNaming.GetMinimum(range));
}
