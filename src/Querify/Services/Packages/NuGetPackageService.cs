using Querify.Core.Ioc;
using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using Querify.Services.Storage;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Querify.Services.Packages;

/// <summary>
/// Cache local des packages NuGet (<see cref="AppPaths.NuGetCacheDirectory"/> par défaut), alimenté depuis nuget.org (seuls
/// l'identifiant et la version sont envoyés). Résolution volontairement simple, sans client NuGet : version minimale de
/// chaque dépendance, cible la plus proche du runtime, assemblies déjà fournies par l'application ignorées ;
/// ni assets natifs (<c>runtimes/</c>) ni analyseurs.
/// </summary>
[AutoRegister(As = typeof(INuGetPackageService))]
public sealed class NuGetPackageService : INuGetPackageService, IDisposable
{
    private const string FlatContainerUrl = "https://api.nuget.org/v3-flatcontainer";
    private const string SearchUrl = "https://azuresearch-usnc.nuget.org/query";
    private const int SearchTake = 15;
    private const string LibFolder = "lib";
    private const string NuspecExtension = ".nuspec";
    private const string TemporaryFolder = ".tmp";
    private const string ArchiveFileName = "package.nupkg";
    private const string ContentFolder = "content";
    private const string NetStandardLibraryId = "NETStandard.Library";
    private const string NetCorePrefix = "Microsoft.NETCore.";

    // Garde-fou : chaque tour télécharge au moins un package manquant, la profondeur des dépendances reste faible.
    private const int MaxRestoreRounds = 25;

    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(2);

    // Assemblies du runtime et de l'application (EF Core, pilotes…) : une dépendance qui les redonne ferait doublon, voire conflit.
    private static readonly Lazy<HashSet<string>> PlatformAssemblies = new(() =>
        ((AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string) ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase));

    private readonly string _cacheDirectory;
    private readonly HttpClient _httpClient;

    // Résolutions complètes déjà faites, invalidées à chaque suppression.
    private readonly ConcurrentDictionary<string, IReadOnlyList<string>> _resolutions = new();

    public NuGetPackageService()
        : this(AppPaths.NuGetCacheDirectory, CreateHttpClient())
    {
    }

    // Tests : dossier temporaire et HttpClient factice ; le service dispose le client.
    internal NuGetPackageService(string cacheDirectory, HttpClient httpClient)
    {
        _cacheDirectory = cacheDirectory;
        _httpClient = httpClient;
    }

    public string CacheDirectory => _cacheDirectory;

    public IReadOnlyList<NuGetCachedPackage> GetCachedPackages()
    {
        if (!Directory.Exists(CacheDirectory))
            return [];

        var packages = new List<NuGetCachedPackage>();
        foreach (var idDirectory in Directory.GetDirectories(CacheDirectory))
        {
            var folderName = Path.GetFileName(idDirectory);
            if (folderName == TemporaryFolder)
                continue;

            foreach (var versionDirectory in Directory.GetDirectories(idDirectory))
            {
                var bytes = new DirectoryInfo(versionDirectory)
                    .EnumerateFiles("*", SearchOption.AllDirectories)
                    .Sum(f => f.Length);

                packages.Add(new NuGetCachedPackage(ReadDisplayId(versionDirectory) ?? folderName, Path.GetFileName(versionDirectory), bytes));
            }
        }

        return packages
            .OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(p => p.Version, Comparer<string>.Create(NuGetPackageNaming.Compare))
            .ToList();
    }

    public async Task<NuGetPackageReference> InstallAsync(string reference, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var package = NuGetReferenceParser.Parse(reference);

        // Sans version : la dernière de nuget.org, même si une plus ancienne est déjà en cache.
        package = package with
        {
            Version = package.Version is null
                ? await GetLatestVersionAsync(package.Id, progress, cancellationToken)
                : NuGetPackageNaming.Normalize(package.Version),
        };

        await RestoreAsync([package], progress, cancellationToken);
        return package;
    }

    public void DeleteCachedPackage(NuGetCachedPackage package)
    {
        if (!NuGetPackageNaming.IsValidId(package.Id))
            throw new InvalidOperationException($"Identifiant de package invalide : « {package.Id} ».");

        var directory = GetPackageDirectory(package.Id, package.Version);
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);

        var idDirectory = Path.GetDirectoryName(directory);
        if (idDirectory is not null && Directory.Exists(idDirectory) && !Directory.EnumerateFileSystemEntries(idDirectory).Any())
            Directory.Delete(idDirectory);

        _resolutions.Clear();
    }

    public async Task<IReadOnlyList<NuGetSearchResult>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        using var response = await GetAsync($"{SearchUrl}?q={Uri.EscapeDataString(query)}&take={SearchTake}&prerelease=false&semVerLevel=2.0.0", query, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);

        try
        {
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return document.RootElement.GetProperty("data")
                .EnumerateArray()
                .Select(ReadSearchResult)
                .ToList();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidOperationException($"Réponse inattendue de nuget.org pour {query} : {ex.Message}", ex);
        }
    }

    private static NuGetSearchResult ReadSearchResult(JsonElement element) => new(
        element.GetProperty("id").GetString() ?? string.Empty,
        element.GetProperty("version").GetString() ?? string.Empty,
        element.TryGetProperty("description", out var description) ? (description.GetString() ?? string.Empty).ReplaceLineEndings(" ").Trim() : string.Empty,
        element.TryGetProperty("totalDownloads", out var downloads) && downloads.TryGetInt64(out var count) ? count : 0);

    public IReadOnlyList<string> GetAssemblyPaths(IReadOnlyList<NuGetPackageReference> packages)
    {
        if (packages.Count == 0)
            return [];

        var key = GetKey(packages);
        if (_resolutions.TryGetValue(key, out var known))
            return known;

        try
        {
            var result = Resolve(packages);
            if (result.Missing.Count == 0)
                _resolutions[key] = result.Assemblies;

            return result.Assemblies;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
        {
            // Appelé à chaque frappe par l'éditeur : l'erreur sera signalée à l'installation ou à l'exécution.
            return [];
        }
    }

    public void Dispose() => _httpClient.Dispose();

    /// <summary>Télécharge ce qui manque au cache jusqu'à ce que les packages et leurs dépendances y soient tous.</summary>
    private async Task RestoreAsync(IReadOnlyList<NuGetPackageReference> packages, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        for (var round = 0; round < MaxRestoreRounds; round++)
        {
            var result = Resolve(packages);
            if (result.Missing.Count == 0)
            {
                _resolutions[GetKey(packages)] = result.Assemblies;
                return;
            }

            foreach (var missing in result.Missing)
                await DownloadAsync(missing, progress, cancellationToken);
        }

        throw new InvalidOperationException("La restauration des packages NuGet n'a pas abouti (dépendances trop profondes).");
    }

    // Identifiant avec sa casse d'origine (les dossiers du cache sont en minuscules) ; null si le nuspec est illisible.
    private static string? ReadDisplayId(string packageDirectory)
    {
        var nuspecPath = Directory.GetFiles(packageDirectory, "*" + NuspecExtension).FirstOrDefault();
        if (nuspecPath is null)
            return null;

        try
        {
            return XDocument.Load(nuspecPath).Descendants().FirstOrDefault(e => e.Name.LocalName == "id")?.Value;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = DownloadTimeout };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Querify");
        return client;
    }

    private static string GetKey(IReadOnlyList<NuGetPackageReference> packages)
        => string.Join('|', packages.Select(p => $"{p.Id}@{p.Version}")).ToLowerInvariant();

    private string GetPackageDirectory(string id, string version)
        => Path.Combine(_cacheDirectory, id.ToLowerInvariant(), version.ToLowerInvariant());

    private string? FindHighestCachedVersion(string id)
    {
        var directory = Path.Combine(_cacheDirectory, id.ToLowerInvariant());
        return Directory.Exists(directory)
            ? NuGetPackageNaming.GetHighest(Directory.GetDirectories(directory).Select(d => Path.GetFileName(d)))
            : null;
    }

    // Parcourt les dépendances présentes dans le cache ; un package absent est noté dans Missing sans être descendu.
    private ResolutionResult Resolve(IReadOnlyList<NuGetPackageReference> roots)
    {
        var resolved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var missing = new List<NuGetPackageReference>();
        var queue = new Queue<NuGetPackageReference>(roots);

        while (queue.Count > 0)
        {
            var request = queue.Dequeue();
            var version = request.Version is null
                ? FindHighestCachedVersion(request.Id)
                : NuGetPackageNaming.Normalize(request.Version);

            if (version is null)
            {
                AddMissing(missing, request);
                continue;
            }

            // Deux packages demandent le même : la plus haute version gagne.
            if (resolved.TryGetValue(request.Id, out var current) && NuGetPackageNaming.Compare(current, version) >= 0)
                continue;

            var directory = GetPackageDirectory(request.Id, version);
            if (!Directory.Exists(directory))
            {
                AddMissing(missing, request with { Version = version });
                continue;
            }

            resolved[request.Id] = version;
            foreach (var dependency in ReadDependencies(directory))
                queue.Enqueue(dependency);
        }

        return new ResolutionResult(missing.Count > 0 ? [] : CollectAssemblies(resolved, roots), missing);
    }

    private static void AddMissing(List<NuGetPackageReference> missing, NuGetPackageReference package)
    {
        if (!missing.Any(m => string.Equals(m.Id, package.Id, StringComparison.OrdinalIgnoreCase) && m.Version == package.Version))
            missing.Add(package);
    }

    private List<string> CollectAssemblies(Dictionary<string, string> resolved, IReadOnlyList<NuGetPackageReference> roots)
    {
        var rootIds = roots.Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var assemblies = new List<string>();

        foreach (var (id, version) in resolved)
        {
            var libDirectory = Path.Combine(GetPackageDirectory(id, version), LibFolder);
            if (!Directory.Exists(libDirectory))
                continue;

            var best = NuGetFrameworkSelector.SelectBest(Directory.GetDirectories(libDirectory), d => Path.GetFileName(d));
            if (best is null)
            {
                // Une dépendance sans cible compatible est ignorée ; pour le package demandé, c'est une erreur.
                if (rootIds.Contains(id))
                    throw new InvalidOperationException(
                        $"Le package {id} {version} ne contient aucune assembly compatible avec .NET {Environment.Version.Major} (net{Environment.Version.Major}.0 ou netstandard2.x).");

                continue;
            }

            assemblies.AddRange(Directory.GetFiles(best, "*.dll"));
        }

        // Une même assembly n'est référencée qu'une fois ; ordre stable pour les clés de cache.
        return assemblies
            .GroupBy(a => Path.GetFileName(a), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<NuGetPackageReference> ReadDependencies(string packageDirectory)
    {
        var nuspecPath = Directory.GetFiles(packageDirectory, "*" + NuspecExtension).FirstOrDefault();
        if (nuspecPath is null)
            return [];

        XDocument document;
        try
        {
            document = XDocument.Load(nuspecPath);
        }
        catch (XmlException ex)
        {
            throw new InvalidOperationException($"Fichier {Path.GetFileName(nuspecPath)} illisible : {ex.Message}", ex);
        }

        var dependencies = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "dependencies");
        if (dependencies is null)
            return [];

        // Groupes par framework ; les anciens packages listent les dépendances directement.
        var groups = dependencies.Elements().Where(e => e.Name.LocalName == "group").ToList();
        var elements = dependencies.Elements();
        if (groups.Count > 0)
        {
            var group = NuGetFrameworkSelector.SelectBest(groups, g => (string?)g.Attribute("targetFramework"));
            elements = group?.Elements() ?? [];
        }

        var result = new List<NuGetPackageReference>();
        foreach (var element in elements.Where(e => e.Name.LocalName == "dependency"))
        {
            var id = (string?)element.Attribute("id");
            var range = (string?)element.Attribute("version");
            var minimum = range is null ? null : NuGetPackageNaming.GetMinimum(range);

            if (id is null || minimum is null || !NuGetPackageNaming.IsValidId(id) || IsProvidedByPlatform(id))
                continue;

            result.Add(new NuGetPackageReference(id, minimum));
        }

        return result;
    }

    private static bool IsProvidedByPlatform(string id)
        => id.Equals(NetStandardLibraryId, StringComparison.OrdinalIgnoreCase)
            || id.StartsWith(NetCorePrefix, StringComparison.OrdinalIgnoreCase)
            || PlatformAssemblies.Value.Contains(id);

    private async Task DownloadAsync(NuGetPackageReference package, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        var id = package.Id.ToLowerInvariant();
        var version = package.Version ?? await GetLatestVersionAsync(package.Id, progress, cancellationToken);
        var directory = GetPackageDirectory(id, version);

        // Version « dernière » : elle peut déjà être en cache, la passe suivante la trouvera.
        if (Directory.Exists(directory))
            return;

        var description = $"{package.Id} {version}";
        progress?.Report($"Téléchargement de {description} depuis nuget.org…");

        var temporaryDirectory = Path.Combine(_cacheDirectory, TemporaryFolder, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);
        try
        {
            var archivePath = Path.Combine(temporaryDirectory, ArchiveFileName);
            using (var response = await GetAsync($"{FlatContainerUrl}/{id}/{version}/{id}.{version}.nupkg", description, cancellationToken))
            await using (var file = File.Create(archivePath))
            {
                await response.Content.CopyToAsync(file, cancellationToken);
            }

            // Extrait à part puis déplacé : un téléchargement interrompu ne laisse jamais un package à moitié présent.
            var contentPath = Path.Combine(temporaryDirectory, ContentFolder);
            await Task.Run(() => Extract(archivePath, contentPath), cancellationToken);

            Directory.CreateDirectory(Path.GetDirectoryName(directory)!);
            Directory.Move(contentPath, directory);
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private async Task<string> GetLatestVersionAsync(string id, IProgress<string>? progress, CancellationToken cancellationToken)
    {
        progress?.Report($"Recherche de la dernière version de {id} sur nuget.org…");

        using var response = await GetAsync($"{FlatContainerUrl}/{id.ToLowerInvariant()}/index.json", id, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);

        List<string> versions;
        try
        {
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            versions = document.RootElement.GetProperty("versions")
                .EnumerateArray()
                .Select(v => v.GetString())
                .OfType<string>()
                .ToList();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidOperationException($"Réponse inattendue de nuget.org pour {id} : {ex.Message}", ex);
        }

        // Une préversion n'est choisie que s'il n'existe aucune version finale.
        return NuGetPackageNaming.GetHighest(versions.Where(v => !v.Contains('-')))
            ?? NuGetPackageNaming.GetHighest(versions)
            ?? throw new InvalidOperationException($"Aucune version du package {id} n'est disponible sur nuget.org.");
    }

    private async Task<HttpResponseMessage> GetAsync(string url, string description, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode)
                return response;

            var status = response.StatusCode;
            response.Dispose();
            throw new InvalidOperationException(status == HttpStatusCode.NotFound
                ? $"Introuvable sur nuget.org : {description}."
                : $"nuget.org a répondu {(int)status} ({description}).");
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"nuget.org est inaccessible ({description}) : {ex.Message}", ex);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException($"Délai dépassé en contactant nuget.org ({description}).");
        }
    }

    // Seuls la description (nuspec) et les assemblies (lib/) servent ; le reste du package n'est pas extrait.
    private static void Extract(string archivePath, string targetDirectory)
    {
        Directory.CreateDirectory(targetDirectory);
        var root = Path.GetFullPath(targetDirectory) + Path.DirectorySeparatorChar;

        try
        {
            using var archive = ZipFile.OpenRead(archivePath);
            foreach (var entry in archive.Entries)
            {
                var name = Uri.UnescapeDataString(entry.FullName);
                var isNuspec = name.EndsWith(NuspecExtension, StringComparison.OrdinalIgnoreCase) && !name.Contains('/');
                var isLib = name.StartsWith(LibFolder + "/", StringComparison.OrdinalIgnoreCase);
                if ((!isNuspec && !isLib) || name.EndsWith('/'))
                    continue;

                var destination = Path.GetFullPath(Path.Combine(root, name));
                if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Archive NuGet invalide : un fichier sort du dossier du package.");

                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                entry.ExtractToFile(destination, overwrite: true);
            }
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidOperationException($"Archive NuGet corrompue : {ex.Message}", ex);
        }
    }

    private sealed record ResolutionResult(IReadOnlyList<string> Assemblies, IReadOnlyList<NuGetPackageReference> Missing);
}
