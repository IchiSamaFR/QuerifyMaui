using Querify.Core.Enums.Editors.Highlighting;
using Querify.Core.Enums.Settings;
using Querify.Core.Models.Editors;

namespace Querify.Core.Models.Settings;

/// <summary>Onglet des options de l'application ; un seul à la fois.</summary>
public sealed class OptionsSession : AbstractSession, IToolSession
{
    public const string TITLE = "Options";

    // Pas de fichier : un document vide, jamais modifié, ne sert qu'au titre de l'onglet.
    public OptionsSession()
        : base(new EditorDocument(TITLE, filePath: null, fileText: string.Empty, SyntaxLanguage.None))
    {
    }

    public WorkspaceTabKind Kind => WorkspaceTabKind.Options;
}
