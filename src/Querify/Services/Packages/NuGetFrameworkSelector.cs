namespace Querify.Services.Packages;

/// <summary>
/// Choix de la cible (dossier <c>lib/&lt;tfm&gt;</c> ou groupe de dépendances) la plus proche du runtime de
/// l'application : la version du runtime d'abord, puis les versions antérieures, puis .NET Standard jusqu'à 2.1.
/// </summary>
internal static class NuGetFrameworkSelector
{
    private static readonly Version MaxNetStandard = new(2, 1);
    // Runtime de l'application (net10.0 aujourd'hui) : une cible plus récente ne se chargerait pas.
    private static readonly Version MaxNet = new(Environment.Version.Major, Environment.Version.Minor);

    // Toute cible .NET (Core) passe avant toute cible .NET Standard.
    private const double NetOffset = 100;
    private const double WindowsBonus = 0.05;
    private const double AnyFrameworkRank = -1;
    private const double MinorDivisor = 10;

    /// <summary>
    /// Rang de compatibilité d'une cible (plus grand = plus proche), ou <see langword="null"/> si elle ne
    /// peut pas être chargée (.NET Framework, autre plateforme, version trop récente…).
    /// </summary>
    public static double? GetRank(string framework)
    {
        string name = framework.Trim().ToLowerInvariant();
        double bonus = 0;

        int dash = name.IndexOf('-');
        if (dash >= 0)
        {
            if (!name[(dash + 1)..].StartsWith("windows", StringComparison.Ordinal))
            {
                return null;
            }

            name = name[..dash];
            bonus = WindowsBonus;
        }

        // Les nuspec anciens écrivent « .NETStandard2.0 ».
        name = name.TrimStart('.');

        if (TryParseVersion(name, "netstandard", out Version? standard))
        {
            return standard <= MaxNetStandard ? ToRank(standard) : null;
        }

        if (TryParseVersion(name, "netcoreapp", out Version? core))
        {
            return core <= MaxNet ? NetOffset + ToRank(core) + bonus : null;
        }

        // « net5.0 » et suivants ; « net48 » (sans point) et « netframework… » sont du .NET Framework.
        if (TryParseVersion(name, "net", out Version? net) && net.Major >= 5)
        {
            return net <= MaxNet ? NetOffset + ToRank(net) + bonus : null;
        }

        return null;
    }

    /// <summary>
    /// Élément dont la cible est la mieux classée ; une cible absente (groupe « pour tous les frameworks »)
    /// passe en dernier. <see langword="null"/> si aucun n'est compatible.
    /// </summary>
    public static T? SelectBest<T>(IEnumerable<T> items, Func<T, string?> frameworkOf)
        where T : class
    {
        T? best = null;
        double bestRank = double.NegativeInfinity;

        foreach (T item in items)
        {
            string? framework = frameworkOf(item);
            double? rank = string.IsNullOrWhiteSpace(framework) ? AnyFrameworkRank : GetRank(framework);
            if (rank is { } value && value > bestRank)
            {
                best = item;
                bestRank = value;
            }
        }

        return best;
    }

    private static bool TryParseVersion(string name, string prefix, out Version version)
    {
        if (name.StartsWith(prefix, StringComparison.Ordinal) && Version.TryParse(name[prefix.Length..], out Version? parsed))
        {
            version = parsed;
            return true;
        }

        version = new Version();
        return false;
    }

    private static double ToRank(Version version) => version.Major + (version.Minor / MinorDivisor);
}
