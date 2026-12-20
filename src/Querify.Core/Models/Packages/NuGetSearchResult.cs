namespace Querify.Core.Models.Packages;

/// <summary>Package trouvé par une recherche sur nuget.org.</summary>
/// <param name="Id">Identifiant du package.</param>
/// <param name="Version">Dernière version (finale si elle existe).</param>
/// <param name="Description">Description sur une ligne.</param>
/// <param name="TotalDownloads">Nombre total de téléchargements.</param>
public sealed record NuGetSearchResult(string Id, string Version, string Description, long TotalDownloads);
