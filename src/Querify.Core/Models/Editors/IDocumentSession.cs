namespace Querify.Core.Models.Editors;

/// <summary>
/// Onglet d'un document : texte edite, enregistrable dans un fichier, renommable (scripts, dashboards). Les menus
/// Enregistrer, Renommer, Copier le chemin... ne s'appliquent qu'a ces onglets.
/// </summary>
public interface IDocumentSession
{
    EditorDocument Document { get; }
}
