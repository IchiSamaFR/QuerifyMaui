using Querify.Core.Models.Packages;

namespace Querify.Core.Services.Packages;

/// <summary>Cache local des packages NuGet, alimenté depuis nuget.org.</summary>
public interface INuGetPackageService
{
    /// <summary>Dossier du cache (un sous-dossier par identifiant puis par version).</summary>
    string CacheDirectory { get; }

    /// <summary>Packages du cache, triés par identifiant puis version décroissante.</summary>
    /// <exception cref="IOException">Cache illisible.</exception>
    IReadOnlyList<NuGetCachedPackage> GetCachedPackages();

    /// <summary>Recherche sur nuget.org (versions finales), les plus pertinents d'abord.</summary>
    /// <exception cref="InvalidOperationException">nuget.org inaccessible ou réponse inattendue.</exception>
    Task<IReadOnlyList<NuGetSearchResult>> SearchAsync(string query, CancellationToken cancellationToken);

    /// <summary>
    /// Télécharge dans le cache le package décrit par <paramref name="reference"/> (URL nuget.org, ligne
    /// PackageReference, commande dotnet add package, « Id Version »…) et ses dépendances.
    /// </summary>
    /// <returns>Le package installé, avec sa version.</returns>
    /// <exception cref="FormatException">Référence ou version illisible.</exception>
    /// <exception cref="InvalidOperationException">Package introuvable, sans assembly compatible, ou nuget.org inaccessible.</exception>
    Task<NuGetPackageReference> InstallAsync(string reference, IProgress<string>? progress, CancellationToken cancellationToken);

    /// <summary>Supprime une version du cache.</summary>
    /// <exception cref="IOException">Fichier en cours d'utilisation.</exception>
    void DeleteCachedPackage(NuGetCachedPackage package);

    /// <summary>Assemblies des packages (et de leurs dépendances) déjà en cache, sans réseau ; vide si l'un manque.</summary>
    IReadOnlyList<string> GetAssemblyPaths(IReadOnlyList<NuGetPackageReference> packages);
}
