using Quill.Code.Completion;
using System.Globalization;
using UraniumUI.Icons.MaterialSymbols;

namespace Querify.Converters;

/// <summary>
/// Glyphe (police MaterialRounded) d'une suggestion d'autocompletion, d'apres son <see cref="CompletionItemKind"/>.
/// Rendu par un simple Label plutot qu'un MauiIcon : les lignes du popup sont recyclees et
/// MauiIcon ne se redessine pas de facon fiable quand son icone change apres coup.
/// </summary>
public sealed class CompletionItemIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CompletionItemKind kind)
            return null;

        return kind switch
        {
            CompletionItemKind.Column => MaterialRounded.View_column,
            CompletionItemKind.Table => MaterialRounded.Table_chart,
            CompletionItemKind.View => MaterialRounded.Visibility,
            CompletionItemKind.Procedure => MaterialRounded.Code,
            CompletionItemKind.Schema => MaterialRounded.Folder,
            CompletionItemKind.Database => MaterialRounded.Database,
            CompletionItemKind.Function => MaterialRounded.Function,
            CompletionItemKind.DataType => MaterialRounded.Tag,
            CompletionItemKind.Snippet or CompletionItemKind.Namespace => MaterialRounded.Data_object,
            CompletionItemKind.Property or CompletionItemKind.Field or CompletionItemKind.Event
                or CompletionItemKind.Constant or CompletionItemKind.EnumMember => MaterialRounded.Text_fields,
            CompletionItemKind.Method or CompletionItemKind.ExtensionMethod => MaterialRounded.Deployed_code,
            CompletionItemKind.Variable or CompletionItemKind.Parameter => MaterialRounded.Description,
            _ when kind.IsType() => MaterialRounded.Category,
            CompletionItemKind.Text => MaterialRounded.Title,
            _ => MaterialRounded.Text_fields,
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

}
