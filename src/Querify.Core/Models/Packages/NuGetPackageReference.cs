namespace Querify.Core.Models.Packages;

/// <summary>Package NuGet demandé.</summary>
/// <param name="Id">Identifiant du package.</param>
/// <param name="Version">Version demandée ; null pour la dernière version disponible.</param>
public sealed record NuGetPackageReference(string Id, string? Version);
