using Querify.Core.Models.Packages;
using Querify.Services.Packages;
using System.Net;
using System.Text;
using Xunit;

namespace Querify.Tests;

public sealed class NuGetPackageServiceTests : IDisposable
{
    private readonly string _cache = Directory.CreateTempSubdirectory("querify-nuget-").FullName;
    private readonly FakeHandler _handler = new();
    private readonly NuGetPackageService _service;

    public NuGetPackageServiceTests()
    {
        _service = new NuGetPackageService(_cache, new HttpClient(_handler));
    }

    [Fact]
    public void GetCachedPackages_MissingCache_IsEmpty()
    {
        using var service = new NuGetPackageService(Path.Combine(_cache, "absent"), new HttpClient());

        Assert.Empty(service.GetCachedPackages());
    }

    [Fact]
    public void GetCachedPackages_IgnoresTemporaryFolder()
    {
        Directory.CreateDirectory(Path.Combine(_cache, ".tmp", "0123"));

        Assert.Empty(_service.GetCachedPackages());
    }

    [Fact]
    public void GetCachedPackages_SortsByIdThenVersionDescending_WithIdCaseFromNuspec()
    {
        AddPackage("Newtonsoft.Json", "9.0.1");
        AddPackage("Newtonsoft.Json", "13.0.3");
        AddPackage("Newtonsoft.Json", "13.0.1");
        File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(_cache, "dapper", "2.1.0")).FullName, "lib.dll"), "0123456789");

        var packages = _service.GetCachedPackages();

        Assert.Equal(
            new[] { ("dapper", "2.1.0"), ("Newtonsoft.Json", "13.0.3"), ("Newtonsoft.Json", "13.0.1"), ("Newtonsoft.Json", "9.0.1") },
            packages.Select(p => (p.Id, p.Version)));
        Assert.Equal(10, packages[0].Bytes);
    }

    [Fact]
    public void DeleteCachedPackage_RemovesVersionThenEmptyIdFolder()
    {
        AddPackage("Foo", "1.0.0");
        AddPackage("Foo", "2.0.0");

        _service.DeleteCachedPackage(new NuGetCachedPackage("Foo", "1.0.0", 0));

        Assert.False(Directory.Exists(Path.Combine(_cache, "foo", "1.0.0")));
        Assert.True(Directory.Exists(Path.Combine(_cache, "foo", "2.0.0")));

        _service.DeleteCachedPackage(new NuGetCachedPackage("Foo", "2.0.0", 0));

        Assert.False(Directory.Exists(Path.Combine(_cache, "foo")));
    }

    [Fact]
    public void DeleteCachedPackage_InvalidId_Throws()
    {
        AddPackage("Foo", "1.0.0");

        Assert.Throws<InvalidOperationException>(() => _service.DeleteCachedPackage(new NuGetCachedPackage("..", "foo", 0)));

        Assert.True(Directory.Exists(Path.Combine(_cache, "foo", "1.0.0")));
    }

    [Fact]
    public void GetAssemblyPaths_MissingDependency_IsEmpty()
    {
        AddPackage("Foo", "1.0.0", Dependencies(("Bar", "[1.0.0, )")), "net8.0");

        Assert.Empty(_service.GetAssemblyPaths([new NuGetPackageReference("Foo", "1.0.0")]));
    }

    [Fact]
    public void GetAssemblyPaths_IncludesCachedDependencies()
    {
        AddPackage("Foo", "1.0.0", Dependencies(("Bar", "[1.0.0, )")), "net8.0");
        AddPackage("Bar", "1.0.0", null, "netstandard2.0");

        var paths = _service.GetAssemblyPaths([new NuGetPackageReference("Foo", "1.0.0")]);

        Assert.Equal(new[] { "Bar.dll", "Foo.dll" }, paths.Select(Path.GetFileName));
    }

    [Fact]
    public void GetAssemblyPaths_PicksClosestTarget()
    {
        AddPackage("Foo", "1.0.0", null, "net48", "netstandard2.0", "net8.0", "net99.0");

        var path = Assert.Single(_service.GetAssemblyPaths([new NuGetPackageReference("Foo", "1.0.0")]));

        Assert.Equal(Path.Combine(_cache, "foo", "1.0.0", "lib", "net8.0", "Foo.dll"), path);
    }

    [Fact]
    public void GetAssemblyPaths_IgnoresDependenciesProvidedByPlatform()
    {
        AddPackage("Foo", "1.0.0", Dependencies(("NETStandard.Library", "2.0.3"), ("Microsoft.NETCore.Platforms", "1.1.0")), "netstandard2.0");

        var path = Assert.Single(_service.GetAssemblyPaths([new NuGetPackageReference("Foo", "1.0.0")]));

        Assert.Equal("Foo.dll", Path.GetFileName(path));
    }

    [Fact]
    public void GetAssemblyPaths_NoCompatibleTarget_IsEmpty()
    {
        AddPackage("Foo", "1.0.0", null, "net48");

        Assert.Empty(_service.GetAssemblyPaths([new NuGetPackageReference("Foo", "1.0.0")]));
    }

    [Fact]
    public async Task SearchAsync_ReadsResults_WithDescriptionOnOneLine()
    {
        _handler.Respond(HttpStatusCode.OK, """
            { "data": [ { "id": "Newtonsoft.Json", "version": "13.0.3", "description": "Json\r\nfor .NET\n", "totalDownloads": 123 } ] }
            """);

        var result = Assert.Single(await _service.SearchAsync("newton soft", CancellationToken.None));

        Assert.Equal(new NuGetSearchResult("Newtonsoft.Json", "13.0.3", "Json for .NET", 123), result);
        var url = _handler.LastRequest!.AbsoluteUri;
        Assert.Contains("q=newton%20soft", url, StringComparison.Ordinal);
        Assert.Contains("prerelease=false", url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SearchAsync_OptionalFieldsMissing_AreDefaulted()
    {
        _handler.Respond(HttpStatusCode.OK, """{ "data": [ { "id": "Foo", "version": "1.0.0" } ] }""");

        var result = Assert.Single(await _service.SearchAsync("foo", CancellationToken.None));

        Assert.Equal(new NuGetSearchResult("Foo", "1.0.0", string.Empty, 0), result);
    }

    [Theory]
    [InlineData("""{ "items": [] }""")]
    [InlineData("""{ "data": [ { "version": "1.0.0" } ] }""")]
    [InlineData("<html></html>")]
    public async Task SearchAsync_UnexpectedResponse_Throws(string body)
    {
        _handler.Respond(HttpStatusCode.OK, body);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SearchAsync("foo", CancellationToken.None));
    }

    [Fact]
    public async Task SearchAsync_ServerError_Throws()
    {
        _handler.Respond(HttpStatusCode.InternalServerError, string.Empty);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SearchAsync("foo", CancellationToken.None));
    }

    public void Dispose()
    {
        _service.Dispose();
        Directory.Delete(_cache, recursive: true);
    }

    private static string Dependencies(params (string Id, string Version)[] dependencies)
        => "<group targetFramework=\"net8.0\">"
            + string.Concat(dependencies.Select(d => $"<dependency id=\"{d.Id}\" version=\"{d.Version}\" />"))
            + "</group>";

    // Dossier du cache comme après un téléchargement : identifiant et version en minuscules, nuspec, lib/<tfm>/<Id>.dll.
    private void AddPackage(string id, string version, string? dependencies = null, params string[] frameworks)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_cache, id.ToLowerInvariant(), version)).FullName;
        File.WriteAllText(Path.Combine(directory, id.ToLowerInvariant() + ".nuspec"), $"""
            <?xml version="1.0" encoding="utf-8"?>
            <package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
              <metadata>
                <id>{id}</id>
                <version>{version}</version>
                <dependencies>{dependencies}</dependencies>
              </metadata>
            </package>
            """);

        foreach (var framework in frameworks)
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(directory, "lib", framework)).FullName, id + ".dll"), string.Empty);
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private HttpStatusCode _status = HttpStatusCode.OK;
        private string _body = string.Empty;

        public Uri? LastRequest { get; private set; }

        public void Respond(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") });
        }
    }
}
