using Quill.Code.Execution;

namespace Querify.Core.Models.Queries;

/// <summary>
/// Acces aux sous-tableaux d'un resultat. Seul endroit lie au submodule Quill.Code : les directives sautent
/// quand le paquet publie les contiendra.
/// </summary>
public static class QueryResultNesting
{
    public static bool HasNested(this QueryResultSet resultSet)
    {
        ArgumentNullException.ThrowIfNull(resultSet);

#if QUILL_SUBMODULE
        return resultSet.Rows.Any(r => r.Nested is not null);
#else
        return false;
#endif
    }

    /// <summary>Vrai pour le sous-tableau d'un objet seul, affiche un membre par ligne.</summary>
    public static bool IsRecordLayout(this QueryResultSet resultSet)
    {
        ArgumentNullException.ThrowIfNull(resultSet);

#if QUILL_SUBMODULE
        return resultSet.IsRecord;
#else
        return false;
#endif
    }

    public static QueryResultSet? NestedAt(this QueryResultRow row, int column)
    {
        ArgumentNullException.ThrowIfNull(row);

#if QUILL_SUBMODULE
        return row.Nested?[column];
#else
        return null;
#endif
    }
}
