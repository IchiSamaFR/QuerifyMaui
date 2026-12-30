using Querify.Core.Models.Editors;
using Querify.Core.Models.Settings;
using Querify.UI.Extensions;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Querify.ViewModels.Pages;

/// <summary>Partie "sauvegarde automatique" : les onglets sont memorises pendant la frappe, pour survivre a un arret brutal.</summary>
public partial class MainVM
{
    /// <summary>Perte maximale en cas de coupure ; regroupe aussi les frappes en une seule ecriture.</summary>
    private static readonly TimeSpan WorkspaceSaveDelay = TimeSpan.FromSeconds(1);

    private bool _isWorkspaceSavePending;
    private bool _isWorkspaceSaving;
    private bool _isWorkspaceClosed;

    private void TrackWorkspaceChanges()
    {
        Sessions.CollectionChanged += OnSessionsChanged;
        Preferences.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(UserPreferences.RestoreOpenTabs))
                RequestWorkspaceSave();
        };
    }

    private void OnSessionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var session in e.OldItems?.OfType<AbstractSession>() ?? [])
            session.Document.PropertyChanged -= OnDocumentChanged;

        foreach (var session in e.NewItems?.OfType<AbstractSession>() ?? [])
            session.Document.PropertyChanged += OnDocumentChanged;

        RequestWorkspaceSave();
    }

    /// <summary>La selection est ignoree : un deplacement du curseur ne justifie pas une ecriture.</summary>
    private void OnDocumentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(EditorDocument.EditorText)
            or nameof(EditorDocument.FileText)
            or nameof(EditorDocument.FilePath)
            or nameof(EditorDocument.FallbackName)
            or nameof(EditorDocument.Language))
        {
            RequestWorkspaceSave();
        }
    }

    private void RequestWorkspaceSave()
    {
        // Avant la restauration, l'ecriture remplacerait les onglets memorises.
        if (!_isWorkspaceRestored || _isWorkspaceClosed)
            return;

        _isWorkspaceSavePending = true;
        if (!_isWorkspaceSaving)
            SaveWorkspaceLoopAsync().FireAndForget("Sauvegarde automatique des onglets en échec.");
    }

    /// <summary>Une ecriture a la fois, au plus une par delai, meme pendant une frappe continue.</summary>
    private async Task SaveWorkspaceLoopAsync()
    {
        _isWorkspaceSaving = true;
        try
        {
            while (_isWorkspaceSavePending)
            {
                await Task.Delay(WorkspaceSaveDelay);
                if (_isWorkspaceClosed)
                    return;

                _isWorkspaceSavePending = false;
                await WriteWorkspaceAsync(keepFileChanges: true);
            }
        }
        finally
        {
            _isWorkspaceSaving = false;
        }
    }
}
