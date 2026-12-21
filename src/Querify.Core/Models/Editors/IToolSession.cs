using Querify.Core.Enums.Settings;

namespace Querify.Core.Models.Editors;

/// <summary>
/// Onglet d'outil de l'application (gestionnaire de packages, options) : un seul a la fois, rien a enregistrer ni a
/// editer ; rouvert tel quel au demarrage.
/// </summary>
public interface IToolSession
{
    /// <summary>Type memorise a la fermeture pour rouvrir l'onglet.</summary>
    WorkspaceTabKind Kind { get; }
}
