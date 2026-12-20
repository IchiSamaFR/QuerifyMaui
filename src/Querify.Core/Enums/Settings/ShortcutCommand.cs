namespace Querify.Core.Enums.Settings;

/// <summary>Action a laquelle un raccourci clavier peut etre assigne ; le nom est enregistre dans les preferences, jamais la valeur.</summary>
public enum ShortcutCommand
{
    /// <summary>Aucune action (valeur par defaut des proprietes attachees).</summary>
    None = 0,

    // ---------- Application (menus) ----------
    NewSqlScript,
    NewLinqScript,
    NewDashboard,
    Open,
    Save,
    SaveAs,
    CloseTab,
    FormatDocument,
    ExecuteQuery,
    CancelExecution,
    ToggleObjectExplorer,
    ToggleLineNumbers,
    ToggleWordWrap,
    OpenPackageManager,
    OpenOptions,

    // ---------- Editeur ----------
    TriggerCompletion,
    TriggerSignatureHelp,
    Find,
    Replace,
    FindNext,
    FindPrevious,
    ZoomIn,
    ZoomOut,
    ZoomReset,
    CommentLines,
    UncommentLines,
    DeleteLines,
    DuplicateLine,
    MoveLinesUp,
    MoveLinesDown,
    InsertLineAbove,
    InsertLineBelow,
}
