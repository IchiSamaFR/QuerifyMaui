using Querify.Core.Enums.Editors.Highlighting;
using Querify.Core.Enums.Settings;
using Querify.Core.Models.Editors;

namespace Querify.Core.Models.Packages;

/// <summary>Onglet du gestionnaire de packages NuGet ; un seul à la fois.</summary>
public sealed class PackageManagerSession : AbstractSession, IToolSession
{
    public const string TITLE = "Gestionnaire de packages";

    // Pas de fichier : un document vide, jamais modifié, ne sert qu'au titre de l'onglet.
    public PackageManagerSession()
        : base(new EditorDocument(TITLE, filePath: null, fileText: string.Empty, SyntaxLanguage.None))
    {
    }

    public WorkspaceTabKind Kind => WorkspaceTabKind.PackageManager;
}
