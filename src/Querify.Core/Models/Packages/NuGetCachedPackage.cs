namespace Querify.Core.Models.Packages;

/// <summary>Package NuGet présent dans le cache local.</summary>
/// <param name="Id">Identifiant du package (casse d'origine).</param>
/// <param name="Version">Version normalisée.</param>
/// <param name="Bytes">Taille occupée sur le disque.</param>
public sealed record NuGetCachedPackage(string Id, string Version, long Bytes);
