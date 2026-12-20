using Querify.Services.Packages;
using Xunit;

namespace Querify.Tests;

public sealed class NuGetReferenceParserTests
{
    [Theory]
    [InlineData("https://www.nuget.org/packages/Newtonsoft.Json", "Newtonsoft.Json", null)]
    [InlineData("https://www.nuget.org/packages/Foo/1.2.3", "Foo", "1.2.3")]
    [InlineData("nuget.org/packages/Foo/1.2.3?tab=readme", "Foo", "1.2.3")]
    public void Parse_PageUrl(string input, string id, string? version) => AssertParsed(input, id, version);

    [Theory]
    [InlineData("//#:package Foo@1.0", "Foo", "1.0")]
    [InlineData("#:package Foo", "Foo", null)]
    [InlineData("#r \"nuget: Foo, 1.0\"", "Foo", "1.0")]
    [InlineData("#r \"nuget: Foo\"", "Foo", null)]
    public void Parse_ScriptDirectives(string input, string id, string? version) => AssertParsed(input, id, version);

    [Theory]
    [InlineData("<PackageReference Include=\"Foo\" Version=\"1.0\" />", "Foo", "1.0")]
    [InlineData("<PackageReference Include=\"Foo\" />", "Foo", null)]
    public void Parse_PackageReference(string input, string id, string? version) => AssertParsed(input, id, version);

    [Theory]
    [InlineData("dotnet add package Foo --version 1.0", "Foo", "1.0")]
    [InlineData("dotnet add MyApp.csproj package Foo", "Foo", null)]
    [InlineData("Install-Package Foo", "Foo", null)]
    [InlineData("Install-Package Foo -Version 1.0", "Foo", "1.0")]
    public void Parse_CommandLines(string input, string id, string? version) => AssertParsed(input, id, version);

    [Theory]
    [InlineData("Foo", "Foo", null)]
    [InlineData("Foo 1.0", "Foo", "1.0")]
    [InlineData("Foo@1.0", "Foo", "1.0")]
    [InlineData("  Foo  ", "Foo", null)]
    public void Parse_SimpleForms(string input, string id, string? version) => AssertParsed(input, id, version);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyText_Throws(string input) => Assert.Throws<FormatException>(() => NuGetReferenceParser.Parse(input));

    [Theory]
    [InlineData("..")]
    [InlineData("Foo!Bar")]
    public void Parse_InvalidId_Throws(string input) => Assert.Throws<FormatException>(() => NuGetReferenceParser.Parse(input));

    private static void AssertParsed(string input, string id, string? version)
    {
        var reference = NuGetReferenceParser.Parse(input);

        Assert.Equal(id, reference.Id);
        Assert.Equal(version, reference.Version);
    }
}
