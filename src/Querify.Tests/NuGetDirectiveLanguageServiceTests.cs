using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using Querify.Languages.Linq.Editors;
using Quill.Code;
using Quill.Code.Analysis;
using Quill.Code.Completion;
using Quill.Code.Editing;
using Xunit;

namespace Querify.Tests;

public sealed class NuGetDirectiveLanguageServiceTests
{
    private readonly FakeInnerService _inner = new();
    private readonly FakePackages _packages = new();
    private readonly NuGetDirectiveLanguageService _service;

    public NuGetDirectiveLanguageServiceTests()
    {
        _service = new NuGetDirectiveLanguageService(_inner, _packages);
    }

    [Theory]
    [InlineData("//#:package Foo", 4)]
    [InlineData("#:pa", 0)]
    [InlineData("    //#:package Foo", 8)]
    [InlineData("\t#:", 1)]
    [InlineData("var x = 1;\n//#:package Foo", 15)]
    [InlineData("var x = 1; //#:package Foo", null)]
    [InlineData("//#", null)]
    [InlineData("", null)]
    public void FindDirectiveStart_AtEndOfCode(string code, int? expected)
        => Assert.Equal(expected, _service.FindDirectiveStart(code, code.Length));

    [Fact]
    public void FindDirectiveStart_OnlyLooksAtTheCaretLine()
    {
        const string code = "//#:package Foo\nvar x";

        Assert.Equal(4, _service.FindDirectiveStart(code, 5));
        Assert.Null(_service.FindDirectiveStart(code, code.Length));
    }

    [Fact]
    public async Task GetCompletionsAsync_OnDirective_ProposesCachedPackages()
    {
        const string code = "//#:package New";

        var list = await _service.GetCompletionsAsync(code, code.Length);

        Assert.Equal(4, list.SpanStart);
        Assert.Equal(11, list.SpanLength);
        Assert.Equal(new[] { "Newtonsoft.Json", "Dapper" }, list.Items.Select(i => i.Label));
        var item = list.Items[0];
        Assert.Equal("13.0.3", item.Detail);
        Assert.Equal("package Newtonsoft.Json@13.0.3", item.TextToInsert);
        Assert.Equal(0, _inner.CompletionCalls);
    }

    [Fact]
    public async Task GetCompletionsAsync_OnShortcut_ReplacesWithFullDirective()
    {
        const string code = "#:New";

        var list = await _service.GetCompletionsAsync(code, code.Length);
        var item = list.Items[0];
        var change = await _service.GetChangeAsync(code, item);

        Assert.Equal("//#:package Newtonsoft.Json@13.0.3", item.TextToInsert);
        Assert.Equal(new CompletionChange(0, 5, "//#:package Newtonsoft.Json@13.0.3"), change);
    }

    [Fact]
    public async Task GetCompletionsAsync_OutsideDirective_DelegatesToInnerService()
    {
        const string code = "var x";

        var list = await _service.GetCompletionsAsync(code, code.Length);

        Assert.Same(_inner.Result, list);
        Assert.Equal(1, _inner.CompletionCalls);
        Assert.Equal(0, _packages.Calls);
    }

    [Fact]
    public async Task GetCompletionsAsync_UnreadableCache_IsEmpty()
    {
        _packages.Error = new IOException("verrouillé");
        const string code = "//#:package ";

        var list = await _service.GetCompletionsAsync(code, code.Length);

        Assert.Same(CompletionList.Empty, list);
        Assert.Equal(0, _inner.CompletionCalls);
    }

    private sealed class FakePackages : INuGetPackageService
    {
        public Exception? Error { get; set; }

        public int Calls { get; private set; }

        public string CacheDirectory => string.Empty;

        public IReadOnlyList<NuGetCachedPackage> GetCachedPackages()
        {
            Calls++;
            if (Error is not null)
                throw Error;

            return [new NuGetCachedPackage("Newtonsoft.Json", "13.0.3", 0), new NuGetCachedPackage("Dapper", "2.1.0", 0)];
        }

        public Task<IReadOnlyList<NuGetSearchResult>> SearchAsync(string query, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<NuGetPackageReference> InstallAsync(string reference, IProgress<string>? progress, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public void DeleteCachedPackage(NuGetCachedPackage package) => throw new NotSupportedException();

        public IReadOnlyList<string> GetAssemblyPaths(IReadOnlyList<NuGetPackageReference> packages) => [];
    }

    private sealed class FakeInnerService : ICodeLanguageService
    {
        public CompletionList Result { get; } = new([new CompletionItem { Label = "var", Kind = CompletionItemKind.Namespace }], 0, 3);

        public int CompletionCalls { get; private set; }

        public string Language => "csharp";

        public Task<CompletionList> GetCompletionsAsync(string code, int position, CancellationToken cancellationToken = default)
        {
            CompletionCalls++;
            return Task.FromResult(Result);
        }

        public Task<CompletionChange> GetChangeAsync(string code, CompletionItem item, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<CodeDiagnostic>> GetDiagnosticsAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CodeDiagnostic>>([]);

        public Task<SignatureHelpInfo?> GetSignatureHelpAsync(string code, int position, CancellationToken cancellationToken = default)
            => Task.FromResult<SignatureHelpInfo?>(null);

        public Task<HoverInfo?> GetHoverAsync(string code, int position, CancellationToken cancellationToken = default)
            => Task.FromResult<HoverInfo?>(null);

        public Task<string> FormatAsync(string code, CodeEditingOptions? options = null, CancellationToken cancellationToken = default)
            => Task.FromResult(code);
    }
}
