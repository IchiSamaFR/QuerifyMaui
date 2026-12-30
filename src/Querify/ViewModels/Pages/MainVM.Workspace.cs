using CommunityToolkit.Mvvm.Messaging;
using Querify.Core.Enums.Settings;
using Querify.Core.Models.Dashboards;
using Querify.Core.Models.Editors;
using Querify.Core.Models.Packages;
using Querify.Core.Models.Settings;
using Querify.UI.Extensions;

namespace Querify.ViewModels.Pages;

/// <summary>Partie "espace de travail" : onglets memorises au fil de l'eau et rouverts au demarrage.</summary>
public partial class MainVM
{
    /// <summary>Faux tant que la restauration n'a pas eu lieu : fermer avant ecraserait les onglets memorises.</summary>
    private bool _isWorkspaceRestored;

    /// <summary>
    /// Vrai si la fenetre peut se fermer : chaque fichier modifie est confirme, « Annuler » garde la fenetre ouverte.
    /// Seuls les onglets sans titre gardent leurs modifications pour la session suivante.
    /// </summary>
    private async Task<bool> CanCloseAsync()
    {
        var keepsUntitled = Preferences.RestoreOpenTabs && _isWorkspaceRestored;

        foreach (var session in Sessions.ToList())
        {
            if (keepsUntitled && !session.Document.HasPath)
                continue;

            if (!await ConfirmDiscardAsync(session))
                return false;
        }

        return true;
    }

    /// <summary>Confirme puis memorise les onglets avant la fermeture ; faux si l'utilisateur annule.</summary>
    public async Task<bool> TryCloseAsync()
    {
        if (!await CanCloseAsync())
            return false;

        // Une sauvegarde automatique ne doit plus remettre des modifications abandonnees.
        _isWorkspaceClosed = true;

        // Connexion de chaque fichier ouvert, retenue avant l'ecriture des preferences.
        foreach (var session in Sessions)
            RememberConnection(session);

        await _preferencesStore.FlushAsync();

        try
        {
            // Dernieres modifications du concepteur pas encore reecrites dans le texte.
            _dashboard.FlushPendingWrites();
            await WriteWorkspaceAsync(keepFileChanges: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Application en cours de fermeture : seul le journal peut encore le signaler.
            WeakReferenceMessenger.Default.LogError(ex, $"Onglets ouverts non mémorisés : {ex.Message}");
        }

        return true;
    }

    /// <param name="keepFileChanges">Garde aussi les modifications non enregistrees des fichiers (reprise apres un arret brutal).</param>
    private async Task WriteWorkspaceAsync(bool keepFileChanges)
    {
        if (!_isWorkspaceRestored)
            return;

        if (!Preferences.RestoreOpenTabs)
        {
            await _workspace.ClearAsync();
            return;
        }

        await _workspace.SaveAsync(new WorkspaceState
        {
            Tabs = Sessions.Select(s => ToTab(s, keepFileChanges)).ToList(),
            UntitledCount = _untitledCount,
            UntitledDashboardCount = _untitledDashboardCount,
        });
    }

    private static WorkspaceTab ToTab(AbstractSession session, bool keepFileChanges)
    {
        var document = session.Document;

        // Un fichier est relu depuis le disque ; a la fermeture, ses modifications ont ete enregistrees ou abandonnees.
        var keepText = !document.HasPath || (keepFileChanges && document.IsDirty);

        return new WorkspaceTab
        {
            Kind = session switch
            {
                DashboardSession => WorkspaceTabKind.Dashboard,
                IToolSession tool => tool.Kind,
                _ => WorkspaceTabKind.CodeEditor,
            },
            FilePath = document.FilePath,
            FallbackName = document.FallbackName,
            Language = document.Language,
            FileText = keepText ? document.FileText : null,
            EditorText = keepText ? document.EditorText : null,
            ConnectionId = session.ConnectionId,
            SelectionAnchor = document.Selection.Anchor,
            SelectionActive = document.Selection.Active,
        };
    }

    /// <summary>Rouvre les onglets memorises (une seule fois) ; un fichier disparu sans modification en cours est ignore.</summary>
    private async Task RestoreWorkspaceAsync(CancellationToken token)
    {
        if (_isWorkspaceRestored)
            return;

        try
        {
            if (!Preferences.RestoreOpenTabs || await _workspace.LoadAsync(token) is not { } state)
                return;

            _untitledCount = Math.Max(_untitledCount, state.UntitledCount);
            _untitledDashboardCount = Math.Max(_untitledDashboardCount, state.UntitledDashboardCount);

            var skipped = 0;
            for (var i = 0; i < state.Tabs.Count; i++)
            {
                var session = await RestoreTabAsync(state.Tabs[i], token);
                if (session is null)
                {
                    skipped++;
                    continue;
                }

                Sessions.Add(session);
            }

            if (Sessions.Count > 0)
                SelectedSession = Sessions[0];

            if (skipped > 0)
                _status.Set($"{skipped} onglet(s) non restauré(s) : fichier introuvable ou illisible.", isError: true);
        }
        finally
        {
            _isWorkspaceRestored = true;
        }
    }

    private async Task<AbstractSession?> RestoreTabAsync(WorkspaceTab tab, CancellationToken token)
    {
        // Pas de fichier derriere le gestionnaire de packages ni les options : l'onglet est simplement rouvert.
        if (tab.Kind == WorkspaceTabKind.PackageManager)
            return new PackageManagerSession();
        if (tab.Kind == WorkspaceTabKind.Options)
            return new OptionsSession();

        string fileText;
        string? editorText = tab.EditorText;

        if (await ReadTabFileAsync(tab.FilePath, token) is { } diskText)
            fileText = diskText;
        else if (editorText is not null)
            fileText = tab.FileText ?? string.Empty;
        else
            return null;

        var document = new EditorDocument(tab.FallbackName, tab.FilePath, fileText, tab.Language);
        if (editorText is not null)
            document.EditorText = editorText;

        var length = document.EditorText.Length;
        document.Selection.Anchor = Math.Clamp(tab.SelectionAnchor, 0, length);
        document.Selection.Active = Math.Clamp(tab.SelectionActive, 0, length);

        AbstractSession session = tab.Kind == WorkspaceTabKind.Dashboard
            ? new DashboardSession(document)
            : new CodeEditorSession(document);

        // Connexion de l'onglet a la fermeture, a defaut celle retenue pour le fichier.
        ApplyRememberedConnection(session, tab.ConnectionId);
        return session;
    }

    /// <summary>Texte du fichier sur le disque ; null sans fichier, ou s'il est introuvable ou illisible.</summary>
    private async Task<string?> ReadTabFileAsync(string? path, CancellationToken token)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        try
        {
            return (await _files.ReadAsync(path, token))?.Text;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
