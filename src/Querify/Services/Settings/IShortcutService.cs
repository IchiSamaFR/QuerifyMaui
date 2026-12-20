using Querify.Core.Enums.Settings;
using Querify.Core.Models.Settings;

namespace Querify.Services.Settings;

/// <summary>Raccourcis clavier en vigueur : ceux d'origine (<see cref="ShortcutCatalog"/>) et ceux modifies dans les preferences.</summary>
public interface IShortcutService
{
    /// <summary>Un raccourci a change (page Options, chargement des preferences).</summary>
    event EventHandler? Changed;

    /// <summary>Un accord vient d'etre execute ailleurs : la premiere combinaison retenue par un editeur ne vaut plus.</summary>
    event EventHandler? PendingChordsReset;

    /// <summary>Leve <see cref="PendingChordsReset"/> (accord de menu termine par la fenetre).</summary>
    void ResetPendingChords();

    /// <summary>Raccourci en vigueur ; null = aucun.</summary>
    ShortcutGesture? Get(ShortcutCommand command);

    /// <summary>Assigne un raccourci (null = aucun) ; enregistre avec les preferences.</summary>
    void Set(ShortcutCommand command, ShortcutGesture? gesture);

    /// <summary>Revient au raccourci d'origine.</summary>
    void Reset(ShortcutCommand command);

    /// <summary>Revient aux raccourcis d'origine pour toutes les actions.</summary>
    void ResetAll();

    /// <summary>Raison pour laquelle <paramref name="gesture"/> ne peut pas etre assigne a l'action ; null s'il est valide.</summary>
    string? Validate(ShortcutCommand command, ShortcutGesture gesture);

    /// <summary>Autres actions dont le raccourci ne peut pas cohabiter avec <paramref name="gesture"/>.</summary>
    IReadOnlyList<ShortcutDefinition> FindConflicts(ShortcutCommand command, ShortcutGesture gesture);

    /// <summary>
    /// Action de <paramref name="scope"/> declenchee par <paramref name="stroke"/>, apres <paramref name="pending"/> (premiere
    /// combinaison d'un accord) le cas echeant. <paramref name="isChordStart"/> : la combinaison commence un accord, attendre la suivante.
    /// </summary>
    ShortcutCommand Match(ShortcutScope scope, ShortcutKeyStroke stroke, ShortcutKeyStroke? pending, out bool isChordStart);
}
