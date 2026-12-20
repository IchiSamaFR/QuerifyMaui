using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using Querify.Languages.Editors;
using Quill.Code;
using Quill.Code.Analysis;
using Quill.Code.Completion;

namespace Querify.Languages.Linq.Editors;

/// <summary>
/// Service LINQ de Quill complété des directives <c>//#:package Id@Version</c> : sur une ligne « //#: », les packages du
/// cache local sont proposés ; partout ailleurs, le service de Quill répond.
/// </summary>
public sealed class NuGetDirectiveLanguageService : ICodeLanguageService, IDirectiveCompletion
{
    // Un commentaire : Roslyn le laisse passer (« #: » seul leve CS9298 hors programme fichier).
    private const string DirectivePrefix = "//#:";
    private const string PackageKeyword = "package";

    private readonly ICodeLanguageService _inner;
    private readonly INuGetPackageService _packages;

    public NuGetDirectiveLanguageService(ICodeLanguageService inner, INuGetPackageService packages)
    {
        _inner = inner;
        _packages = packages;
    }

    public string Language => _inner.Language;

    public int? FindDirectiveStart(string code, int position)
    {
        ArgumentNullException.ThrowIfNull(code);
        position = Math.Clamp(position, 0, code.Length);
        if (position == 0)
            return null;

        var lineStart = code.LastIndexOf('\n', position - 1) + 1;
        var start = lineStart;
        while (start < position && code[start] is ' ' or '\t')
            start++;

        return position - start >= DirectivePrefix.Length && string.CompareOrdinal(code, start, DirectivePrefix, 0, DirectivePrefix.Length) == 0
            ? start + DirectivePrefix.Length
            : null;
    }

    public async Task<CompletionList> GetCompletionsAsync(string code, int position, CancellationToken cancellationToken = default)
    {
        if (FindDirectiveStart(code, position) is not { } start)
            return await _inner.GetCompletionsAsync(code, position, cancellationToken);

        IReadOnlyList<NuGetCachedPackage> packages;
        try
        {
            packages = await Task.Run(_packages.GetCachedPackages, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Cache illisible : pas de suggestion, le gestionnaire de packages signale l'erreur.
            return CompletionList.Empty;
        }

        var data = new DirectiveSpan(start, position - start);
        var items = packages
            .Select(p => new CompletionItem
            {
                Label = p.Id,
                Kind = CompletionItemKind.Namespace,
                Detail = p.Version,
                InsertText = $"{PackageKeyword} {p.Id}@{p.Version}",
                // Filtré aussi bien sur « Newt » que sur « package Newt ».
                FilterText = $"{PackageKeyword} {p.Id}@{p.Version}",
                Data = data,
            })
            .ToList();

        return new CompletionList(items, start, position - start);
    }

    public Task<CompletionChange> GetChangeAsync(string code, CompletionItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Data is DirectiveSpan span
            ? Task.FromResult(new CompletionChange(span.Start, span.Length, item.TextToInsert))
            : _inner.GetChangeAsync(code, item, cancellationToken);
    }

    public Task<IReadOnlyList<CodeDiagnostic>> GetDiagnosticsAsync(string code, CancellationToken cancellationToken = default)
        => _inner.GetDiagnosticsAsync(code, cancellationToken);

    public Task<SignatureHelpInfo?> GetSignatureHelpAsync(string code, int position, CancellationToken cancellationToken = default)
        => FindDirectiveStart(code, position) is null ? _inner.GetSignatureHelpAsync(code, position, cancellationToken) : Task.FromResult<SignatureHelpInfo?>(null);

    public Task<HoverInfo?> GetHoverAsync(string code, int position, CancellationToken cancellationToken = default)
        => FindDirectiveStart(code, position) is null ? _inner.GetHoverAsync(code, position, cancellationToken) : Task.FromResult<HoverInfo?>(null);

    private sealed record DirectiveSpan(int Start, int Length);
}
