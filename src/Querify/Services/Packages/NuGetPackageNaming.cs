using System.Globalization;
using System.Text.RegularExpressions;

namespace Querify.Services.Packages;

/// <summary>
/// Identifiants et versions NuGet : validation, normalisation (forme des dossiers du cache et des URL de nuget.org)
/// et comparaison. SemVer simplifié : les suffixes de préversion sont comparés comme du texte.
/// </summary>
internal static partial class NuGetPackageNaming
{
    private const int MaxPartCount = 4;
    private const int NormalizedPartCount = 3;

    [GeneratedRegex(@"^[A-Za-z0-9_]+([.\-][A-Za-z0-9_]+)*$")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"^[0-9A-Za-z]+([.\-][0-9A-Za-z]+)*$")]
    private static partial Regex PrereleasePattern();

    /// <summary>
    /// Vrai pour un identifiant sûr : il sert de nom de dossier, donc ni séparateur de chemin ni « .. ».
    /// </summary>
    public static bool IsValidId(string id) => IdPattern().IsMatch(id);

    /// <summary>
    /// Forme canonique en minuscules (<c>1.0</c> → <c>1.0.0</c>).
    /// </summary>
    /// <exception cref="FormatException">Version illisible.</exception>
    public static string Normalize(string version)
    {
        (string core, string? prerelease) = Split(version.Trim());
        string[] parts = core.Split('.');

        if (parts.Length > MaxPartCount
            || !parts.All(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            || (prerelease is not null && !PrereleasePattern().IsMatch(prerelease)))
        {
            throw new FormatException($"Version NuGet invalide : « {version} ».");
        }

        List<int> numbers = parts.Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToList();
        while (numbers.Count < NormalizedPartCount)
        {
            numbers.Add(0);
        }

        // La quatrième composante nulle est omise par nuget.org.
        if (numbers.Count == MaxPartCount && numbers[^1] == 0)
        {
            numbers.RemoveAt(numbers.Count - 1);
        }

        string normalized = string.Join('.', numbers);
        return (prerelease is null ? normalized : $"{normalized}-{prerelease}").ToLowerInvariant();
    }

    /// <summary>
    /// Compare deux versions : une version finale l'emporte sur une préversion de mêmes chiffres.
    /// </summary>
    public static int Compare(string left, string right)
    {
        (string leftCore, string? leftPrerelease) = Split(left);
        (string rightCore, string? rightPrerelease) = Split(right);

        int[] leftParts = ParseParts(leftCore);
        int[] rightParts = ParseParts(rightCore);
        for (int i = 0; i < MaxPartCount; i++)
        {
            int result = leftParts[i].CompareTo(rightParts[i]);
            if (result != 0)
            {
                return result;
            }
        }

        if (leftPrerelease is null || rightPrerelease is null)
        {
            return (leftPrerelease is null ? 1 : 0) - (rightPrerelease is null ? 1 : 0);
        }

        return string.Compare(leftPrerelease, rightPrerelease, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// La plus haute des versions, ou <see langword="null"/> si la liste est vide.
    /// </summary>
    public static string? GetHighest(IEnumerable<string> versions)
    {
        string? highest = null;
        foreach (string version in versions)
        {
            if (highest is null || Compare(version, highest) > 0)
            {
                highest = version;
            }
        }

        return highest;
    }

    /// <summary>
    /// Borne basse d'une plage de dépendance (<c>[1.0, 2.0)</c> → <c>1.0</c>, <c>1.0</c> → <c>1.0</c>), choisie comme
    /// NuGet : la plus petite version qui convient. <see langword="null"/> si la plage n'a pas de borne basse.
    /// </summary>
    public static string? GetMinimum(string range)
    {
        string value = range.Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (value[0] is not ('[' or '('))
        {
            return value;
        }

        string lower = value.Trim('[', ']', '(', ')').Split(',')[0].Trim();
        return lower.Length == 0 ? null : lower;
    }

    private static (string Core, string? Prerelease) Split(string version)
    {
        int metadata = version.IndexOf('+');
        string value = metadata >= 0 ? version[..metadata] : version;

        int dash = value.IndexOf('-');
        return dash >= 0 ? (value[..dash], value[(dash + 1)..]) : (value, null);
    }

    private static int[] ParseParts(string core)
    {
        var parts = new int[MaxPartCount];
        string[] texts = core.Split('.');
        for (int i = 0; i < Math.Min(texts.Length, MaxPartCount); i++)
        {
            int.TryParse(texts[i], NumberStyles.None, CultureInfo.InvariantCulture, out parts[i]);
        }

        return parts;
    }
}
