using UraniumUI.Icons.MaterialSymbols;
using Querify.Core.Enums.Databases;
using System.Globalization;

namespace Querify.Converters;

/// <summary>Glyphe MaterialRounded d'un noeud de l'explorateur : Kind, IsExpanded, IsPrimaryKey, IsForeignKey.</summary>
public sealed class ExplorerNodeIconConverter : IMultiValueConverter
{
    public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [ExplorerNodeKind kind, bool isExpanded, bool isPrimaryKey, bool isForeignKey])
            return null;

        return kind switch
        {
            ExplorerNodeKind.Connection => MaterialRounded.Dns,
            ExplorerNodeKind.Database => MaterialRounded.Database,
            ExplorerNodeKind.Table => MaterialRounded.Table_chart,
            ExplorerNodeKind.View => MaterialRounded.Visibility,
            ExplorerNodeKind.StoredProcedure => MaterialRounded.Code,
            ExplorerNodeKind.Column when isPrimaryKey => MaterialRounded.Key,
            ExplorerNodeKind.Column when isForeignKey => MaterialRounded.Link,
            ExplorerNodeKind.Column => MaterialRounded.View_column,
            ExplorerNodeKind.Message => MaterialRounded.Info,
            _ => isExpanded ? MaterialRounded.Folder_open : MaterialRounded.Folder,
        };
    }

    public object?[]? ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
