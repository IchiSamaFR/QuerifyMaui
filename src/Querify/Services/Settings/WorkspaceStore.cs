using CommunityToolkit.Mvvm.Messaging;
using Querify.Core.Ioc;
using Querify.Core.Models.Settings;
using Querify.Helpers.Tools;
using Querify.Services.Storage;
using Querify.UI.Extensions;

namespace Querify.Services.Settings;

/// <inheritdoc cref="IWorkspaceStore"/>
[AutoRegister(As = typeof(IWorkspaceStore))]
public sealed class WorkspaceStore : IWorkspaceStore
{
    private const string FileName = "workspace.json";

    /// <summary>L'ecriture de fermeture attend une sauvegarde automatique encore en cours.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath = Path.Combine(AppPaths.DataDirectory, FileName);

    /// <inheritdoc/>
    public async Task<WorkspaceState?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var result = await JsonFile.ReadAsync<WorkspaceState>(_filePath, cancellationToken);
        if (result.Status is JsonFileStatus.Missing or JsonFileStatus.Loaded)
            return result.Value;

        // Demarrer sans onglets restaures plutot que bloquer ; la copie garde les textes non enregistres
        // que la prochaine sauvegarde ecrasera.
        var backupPath = result.BackupPath ?? CorruptFileHelper.Backup(_filePath);
        WeakReferenceMessenger.Default.LogError(result.Error!, backupPath is null
            ? $"Onglets précédents non restaurés : {FileName} illisible."
            : $"Onglets précédents non restaurés : copie conservée sous {Path.GetFileName(backupPath)}.");
        return null;
    }

    /// <inheritdoc/>
    public async Task SaveAsync(WorkspaceState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        await _gate.WaitAsync();
        try
        {
            var json = await Task.Run(() => JsonFile.Serialize(state));
            await JsonFile.WriteAllTextAsync(_filePath, json);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc/>
    public async Task ClearAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
        finally
        {
            _gate.Release();
        }
    }
}
