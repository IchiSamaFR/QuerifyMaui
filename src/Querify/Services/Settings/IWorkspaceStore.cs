using Querify.Core.Models.Settings;

namespace Querify.Services.Settings;

/// <summary>Persistance des onglets ouverts (workspace.json dans AppDataDirectory).</summary>
public interface IWorkspaceStore
{
    /// <summary>Onglets memorises, ou null s'il n'y en a pas (ou si le fichier est illisible).</summary>
    Task<WorkspaceState?> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Serialise et ecrit en arriere-plan ; <paramref name="state"/> ne doit plus etre modifie ensuite.</summary>
    Task SaveAsync(WorkspaceState state);

    Task ClearAsync();
}
