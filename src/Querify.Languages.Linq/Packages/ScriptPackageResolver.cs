using Querify.Core.Ioc;
using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using System.Text.RegularExpressions;

namespace Querify.Languages.Linq.Packages;

/// <summary>
/// Packages déclarés par un script LINQ (<c>//#:package Id@Version</c>, version facultative = la plus haute du cache)
/// et leurs assemblies dans le cache local, sans réseau.
/// </summary>
[AutoRegister]
public sealed partial class ScriptPackageResolver
{
    private readonly INuGetPackageService _packages;

    public ScriptPackageResolver(INuGetPackageService packages)
    {
        _packages = packages;
        Resolve = ResolveAssemblies;
    }

    /// <summary>
    /// Assemblies des packages du script. Instance unique : Quill garde un service C# par délégué, partagé par
    /// l'éditeur et l'exécution.
    /// </summary>
    public Func<string, IReadOnlyList<string>> Resolve { get; }

    [GeneratedRegex(@"^[ \t]*//#:package[ \t]+(?<id>[^\s@]+)(?:@(?<version>\S+))?[ \t]*$", RegexOptions.Multiline)]
    private static partial Regex PackageDirective();

    /// <summary>Packages déclarés par le script.</summary>
    public static IReadOnlyList<NuGetPackageReference> Parse(string code)
        => PackageDirective().Matches(code)
            .Select(m => new NuGetPackageReference(m.Groups["id"].Value, m.Groups["version"] is { Success: true } version ? version.Value : null))
            .ToList();

    /// <summary>Packages déclarés absents du cache : le script ne compilera pas sans eux.</summary>
    public IReadOnlyList<NuGetPackageReference> FindMissing(string code)
    {
        var cached = _packages.GetCachedPackages();
        return Parse(code)
            .Where(p => !cached.Any(c => string.Equals(c.Id, p.Id, StringComparison.OrdinalIgnoreCase)
                && (p.Version is null || string.Equals(c.Version, p.Version, StringComparison.OrdinalIgnoreCase))))
            .ToList();
    }

    private IReadOnlyList<string> ResolveAssemblies(string code)
    {
        var packages = Parse(code);
        return packages.Count == 0 ? [] : _packages.GetAssemblyPaths(packages);
    }
}
