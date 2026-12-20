namespace Querify.Services.Storage;

/// <summary>Emplacements des donnees de l'application.</summary>
public static class AppPaths
{
    /// <summary>%LOCALAPPDATA%\querify\Data ; remplace AppDataDirectory, qui insere le nom de l'editeur dans le chemin.</summary>
    public static string DataDirectory { get; } = Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Querify", "Data")).FullName;

    /// <summary>%LOCALAPPDATA%\querify\Cache\NuGet : packages NuGet téléchargés (créé au premier téléchargement).</summary>
    public static string NuGetCacheDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Querify", "Cache", "NuGet");
}
