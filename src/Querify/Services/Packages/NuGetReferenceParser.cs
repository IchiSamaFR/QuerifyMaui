using Querify.Core.Models.Packages;
using System.Text.RegularExpressions;

namespace Querify.Services.Packages;

/// <summary>
/// Reconnaît un package NuGet dans un texte collé : page nuget.org, directive <c>//#:package Id@Version</c> ou
/// <c>#r "nuget: Id, Version"</c>, ligne <c>PackageReference</c>, commande <c>dotnet add package</c> /
/// <c>Install-Package</c>, ou simplement « Id », « Id Version », « Id@Version ».
/// </summary>
internal static partial class NuGetReferenceParser
{
    [GeneratedRegex(@"nuget\.org/packages/(?<id>[^/?#\s]+)(?:/(?<version>[^/?#\s]+))?", RegexOptions.IgnoreCase)]
    private static partial Regex PageUrl();

    [GeneratedRegex(@"^\s*(?://)?#:package\s+(?<id>[^\s@]+)(?:@(?<version>\S+))?\s*$")]
    private static partial Regex PackageDirective();

    [GeneratedRegex("""^\s*#r\s+"nuget:\s*(?<id>[^\s,"]+)\s*(?:,\s*(?<version>[^\s"]+))?\s*"\s*;?\s*$""")]
    private static partial Regex ReferenceDirective();

    [GeneratedRegex("""\bInclude\s*=\s*"(?<id>[^"]+)"(?:.*?\bVersion\s*=\s*"(?<version>[^"]+)")?""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex PackageReference();

    [GeneratedRegex(@"(?:dotnet\s+add\s+(?:\S+\s+)?package|Install-Package)\s+(?<id>\S+)(?:.*?--?version\s+(?<version>\S+))?", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex CommandLine();

    [GeneratedRegex(@"[\s@,/]+")]
    private static partial Regex Separators();

    /// <exception cref="FormatException">Texte vide ou identifiant de package invalide.</exception>
    public static NuGetPackageReference Parse(string input)
    {
        var text = input.Trim();
        if (text.Length == 0)
            throw new FormatException("Saisissez une URL nuget.org ou une référence de package.");

        foreach (var pattern in new[] { PageUrl(), PackageDirective(), ReferenceDirective(), PackageReference(), CommandLine() })
        {
            var match = pattern.Match(text);
            if (match.Success)
                return Create(match.Groups["id"].Value, match.Groups["version"] is { Success: true } version ? version.Value : null);
        }

        var tokens = Separators().Split(text).Where(t => t.Length > 0).ToArray();
        return Create(tokens[0], tokens.Length > 1 ? tokens[1] : null);
    }

    private static NuGetPackageReference Create(string id, string? version)
    {
        if (!NuGetPackageNaming.IsValidId(id))
            throw new FormatException($"Identifiant de package NuGet invalide : « {id} ».");

        return new NuGetPackageReference(id, string.IsNullOrWhiteSpace(version) ? null : version);
    }
}
