using Quill.Code.Execution;


namespace Querify.Core.Models.Queries;

/// <summary>
/// Onglet du panneau de resultats : soit un jeu de resultats, soit la liste des messages.
/// </summary>
public sealed record QueryResultsTab(string Title, QueryResultSet? ResultSet)
{
    /// <summary>Resultat a sous-tableaux (Dump(expand: true)), que la grille ne sait pas afficher.</summary>
    public QueryResultSet? NestedResult { get; } = ResultSet?.HasNested() == true ? ResultSet : null;

    public QueryResultSet? GridResult => NestedResult is null ? ResultSet : null;

    public bool IsGridResult => GridResult is not null;

    public bool IsNestedResult => NestedResult is not null;

    public bool IsMessages => ResultSet is null;
}
