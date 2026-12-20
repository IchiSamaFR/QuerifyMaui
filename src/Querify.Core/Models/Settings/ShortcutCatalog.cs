using Querify.Core.Enums.Settings;

namespace Querify.Core.Models.Settings;

/// <summary>Toutes les actions assignables, dans l'ordre de la page Options, avec leur raccourci d'origine.</summary>
public static class ShortcutCatalog
{
    private const string FileCategory = "Fichier";
    private const string EditCategory = "Édition";
    private const string ViewCategory = "Affichage";
    private const string QueryCategory = "Requête";
    private const string ToolsCategory = "Outils";
    private const string EditorCategory = "Éditeur de code";
    private const string SearchCategory = "Recherche";

    private const ShortcutModifiers Ctrl = ShortcutModifiers.Control;
    private const ShortcutModifiers Shift = ShortcutModifiers.Shift;
    private const ShortcutModifiers Alt = ShortcutModifiers.Alt;

    public static IReadOnlyList<ShortcutDefinition> All { get; } =
    [
        App(ShortcutCommand.NewSqlScript, FileCategory, "Nouveau script SQL"),
        App(ShortcutCommand.NewLinqScript, FileCategory, "Nouveau script LINQ"),
        App(ShortcutCommand.NewDashboard, FileCategory, "Nouveau tableau de bord"),
        App(ShortcutCommand.Open, FileCategory, "Ouvrir", Gesture(Ctrl, "O")),
        App(ShortcutCommand.Save, FileCategory, "Enregistrer", Gesture(Ctrl, "S")),
        App(ShortcutCommand.SaveAs, FileCategory, "Enregistrer sous"),
        App(ShortcutCommand.CloseTab, FileCategory, "Fermer l'onglet"),
        App(ShortcutCommand.FormatDocument, EditCategory, "Mettre en forme le document", Gesture(Shift | Alt, "F")),
        App(ShortcutCommand.ToggleObjectExplorer, ViewCategory, "Explorateur d'objets"),
        App(ShortcutCommand.ToggleLineNumbers, ViewCategory, "Numéros de ligne"),
        App(ShortcutCommand.ToggleWordWrap, ViewCategory, "Retour à la ligne"),
        App(ShortcutCommand.ExecuteQuery, QueryCategory, "Exécuter", Gesture(ShortcutModifiers.None, "F5")),
        App(ShortcutCommand.CancelExecution, QueryCategory, "Annuler l'exécution"),
        App(ShortcutCommand.OpenPackageManager, ToolsCategory, "Gestionnaire de packages"),
        App(ShortcutCommand.OpenOptions, ToolsCategory, "Options"),

        Editor(ShortcutCommand.TriggerCompletion, EditorCategory, "Afficher l'autocomplétion", Gesture(Ctrl, "Space")),
        Editor(ShortcutCommand.TriggerSignatureHelp, EditorCategory, "Afficher la signature", Gesture(Ctrl | Shift, "Space")),
        Editor(ShortcutCommand.CommentLines, EditorCategory, "Commenter les lignes", Chord(Ctrl, "K", Ctrl, "C")),
        Editor(ShortcutCommand.UncommentLines, EditorCategory, "Décommenter les lignes", Chord(Ctrl, "K", Ctrl, "U")),
        Editor(ShortcutCommand.DeleteLines, EditorCategory, "Supprimer les lignes", Gesture(Ctrl | Shift, "K")),
        Editor(ShortcutCommand.DuplicateLine, EditorCategory, "Dupliquer la ligne ou la sélection", Gesture(Ctrl, "D")),
        Editor(ShortcutCommand.MoveLinesUp, EditorCategory, "Monter les lignes", Gesture(Alt, "Up")),
        Editor(ShortcutCommand.MoveLinesDown, EditorCategory, "Descendre les lignes", Gesture(Alt, "Down")),
        Editor(ShortcutCommand.InsertLineAbove, EditorCategory, "Insérer une ligne au-dessus", Gesture(Ctrl, "Enter")),
        Editor(ShortcutCommand.InsertLineBelow, EditorCategory, "Insérer une ligne en dessous", Gesture(Ctrl | Shift, "Enter")),
        Editor(ShortcutCommand.ZoomIn, EditorCategory, "Zoom avant", Gesture(Ctrl, "Plus")),
        Editor(ShortcutCommand.ZoomOut, EditorCategory, "Zoom arrière", Gesture(Ctrl, "Minus")),
        Editor(ShortcutCommand.ZoomReset, EditorCategory, "Zoom à 100 %", Gesture(Ctrl, "D0")),
        Editor(ShortcutCommand.Find, SearchCategory, "Rechercher", Gesture(Ctrl, "F")),
        Editor(ShortcutCommand.Replace, SearchCategory, "Remplacer", Gesture(Ctrl, "H")),
        Editor(ShortcutCommand.FindNext, SearchCategory, "Occurrence suivante", Gesture(ShortcutModifiers.None, "F3")),
        Editor(ShortcutCommand.FindPrevious, SearchCategory, "Occurrence précédente", Gesture(Shift, "F3")),
    ];

    private static readonly Dictionary<ShortcutCommand, ShortcutDefinition> ByCommand = All.ToDictionary(d => d.Command);

    public static ShortcutDefinition Get(ShortcutCommand command) => ByCommand[command];

    private static ShortcutDefinition App(ShortcutCommand command, string category, string label, ShortcutGesture? gesture = null)
        => new(command, ShortcutScope.Application, category, label, gesture);

    private static ShortcutDefinition Editor(ShortcutCommand command, string category, string label, ShortcutGesture gesture)
        => new(command, ShortcutScope.Editor, category, label, gesture);

    private static ShortcutGesture Gesture(ShortcutModifiers modifiers, string key) => new(new ShortcutKeyStroke(modifiers, key));

    private static ShortcutGesture Chord(ShortcutModifiers firstModifiers, string firstKey, ShortcutModifiers secondModifiers, string secondKey)
        => new(new ShortcutKeyStroke(firstModifiers, firstKey), new ShortcutKeyStroke(secondModifiers, secondKey));
}
