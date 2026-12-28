using Querify.Core.Enums.Editors.Highlighting;
using Quill.Code.Editing;
using RichEdit.Maui;
using NativeCodeEditor = CodeEdit.Maui.CodeEditor;

namespace Querify.Views.Controls.Editors.Editing;

/// <summary>
/// Curseur contre un crochet : lui et son crochet associe sont encadres d'un fond. Les crochets des chaines
/// et des commentaires sont ignores.
/// </summary>
public sealed class BracketMatchController : IDisposable
{
    private readonly NativeCodeEditor _editor;
    private readonly Func<SyntaxLanguage> _language;
    private readonly RichTextDecorationLayer _layer;
    private readonly RichTextDecorationStyle _style;

    private static readonly RichTextDecorationStyle NoBackground = new() { BackgroundColor = Colors.Transparent, UnderlineColor = Colors.Transparent, Underline = RichTextUnderlineStyle.None };

    /// <summary>Decoupe du dernier texte analyse : un simple deplacement du curseur ne relit pas le document.</summary>
    private (RichTextRevision Revision, SyntaxLanguage Language, SourceRegion[] Regions)? _scan;

    private bool _isScheduled;
    private bool _isDisposed;

    public BracketMatchController(NativeCodeEditor editor, Func<SyntaxLanguage> language)
    {
        _editor = editor;
        _language = language;
        _layer = editor.Decorations.CreateLayer();
        _style = new RichTextDecorationStyle { BackgroundColor = ResourceColor("FluentiaAccent", Colors.SteelBlue).WithAlpha(0.35f) };

        _editor.SelectionChanged += OnEditorChanged;
        _editor.ContentChanged += OnEditorChanged;
        _editor.DocumentChanged += OnEditorChanged;
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _editor.SelectionChanged -= OnEditorChanged;
        _editor.ContentChanged -= OnEditorChanged;
        _editor.DocumentChanged -= OnEditorChanged;
        _layer.Dispose();
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        if (_isScheduled || _isDisposed)
            return;

        _isScheduled = true;
        _editor.Dispatcher.Dispatch(Refresh);
    }

    private void Refresh()
    {
        _isScheduled = false;
        if (_isDisposed)
            return;

        var selection = _editor.SelectionState;
        var snapshot = _editor.Document.CurrentSnapshot;
        var text = snapshot.Text;

        (int Open, int Close)? pair = null;
        if (selection.IsEmpty && snapshot.Length > 0)
        {
            var language = _language();
            if (_scan is not { } scan || scan.Revision != snapshot.Revision || scan.Language != language)
            {
                scan = (snapshot.Revision, language, SourceScanner.Classify(text, EditorSyntax.For(language)));
                _scan = scan;
            }

            // Comme VS : fermant juste avant le curseur, puis ouvrant juste apres.
            if (BracketMatcher.FindPair(text, selection.Active, scan.Regions) is { } found)
                pair = (found.Open, found.Close);
        }

        // Un Clear ne repeint pas un fond etire par l'edition : on le recouvre d'un fond transparent.
        _layer.TrySet(snapshot.Revision, BuildDecorations(text.Length, pair));
    }

    private RichTextDecoration[] BuildDecorations(int length, (int Open, int Close)? pair)
    {
        if (pair is not { } p)
            return length == 0 ? [] : [new(new RichTextRange(0, length), NoBackground)];

        List<RichTextDecoration> decorations = new(5);
        var position = 0;

        foreach (var index in new[] { Math.Min(p.Open, p.Close), Math.Max(p.Open, p.Close) })
        {
            if (index > position)
                decorations.Add(new(new RichTextRange(position, index - position), NoBackground));

            decorations.Add(new(new RichTextRange(index, 1), _style));
            position = index + 1;
        }

        if (length > position)
            decorations.Add(new(new RichTextRange(position, length - position), NoBackground));

        return [.. decorations];
    }

    private static Color ResourceColor(string key, Color fallback)
        => Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color ? color : fallback;
}
