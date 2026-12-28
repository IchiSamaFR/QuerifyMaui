using CommunityToolkit.Maui;
using Querify.Core.Models.Queries;
using Quill.Code.Execution;
using System.Globalization;

namespace Querify.Views.Controls.Queries;

/// <summary>
/// Tableau d'un resultat de Dump(expand: true) : une cellule peut contenir un autre tableau, repliable.
/// </summary>
public partial class NestedTableView : ContentView
{
    // Pas de virtualisation : les lignes sont creees par paquets, et seules les premieres deplient leurs listes.
    private const int PAGE_SIZE = 50;
    private const int AUTO_OPEN_ROWS = 10;

    private int _displayedRows;

    [BindableProperty(PropertyChangedMethodName = nameof(OnResultSetChanged))]
    public partial QueryResultSet? ResultSet { get; set; }

    public NestedTableView()
    {
        InitializeComponent();
    }

    static void OnResultSetChanged(BindableObject bindable, object oldValue, object newValue)
        => (bindable as NestedTableView)?.Rebuild();

    private void Rebuild()
    {
        TableGrid.Children.Clear();
        TableGrid.RowDefinitions.Clear();
        TableGrid.ColumnDefinitions.Clear();
        MoreButton.IsVisible = false;
        _displayedRows = 0;

        if (ResultSet is not { Columns.Count: > 0 } resultSet)
            return;

        var isRecord = resultSet.IsRecordLayout();
        var columnCount = isRecord ? 2 : resultSet.Columns.Count;
        for (var i = 0; i < columnCount; i++)
            TableGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        if (isRecord)
        {
            AddRecord(resultSet);
            return;
        }

        var header = AddRowDefinition();
        for (var i = 0; i < resultSet.Columns.Count; i++)
            TableGrid.Add(CreateHeader(resultSet.Columns[i]), i, header);

        AppendRows();
    }

    /// <summary>Un objet seul : un membre par ligne.</summary>
    private void AddRecord(QueryResultSet resultSet)
    {
        foreach (var row in resultSet.Rows)
        {
            for (var i = 0; i < resultSet.Columns.Count; i++)
            {
                var gridRow = AddRowDefinition();
                TableGrid.Add(CreateHeader(resultSet.Columns[i]), 0, gridRow);
                TableGrid.Add(CreateCell(row, i, isOpen: false), 1, gridRow);
            }
        }
    }

    private void AppendRows()
    {
        if (ResultSet is not { } resultSet)
            return;

        var end = Math.Min(resultSet.Rows.Count, _displayedRows + PAGE_SIZE);
        for (; _displayedRows < end; _displayedRows++)
        {
            var gridRow = AddRowDefinition();
            for (var i = 0; i < resultSet.Columns.Count; i++)
                TableGrid.Add(CreateCell(resultSet.Rows[_displayedRows], i, _displayedRows < AUTO_OPEN_ROWS), i, gridRow);
        }

        var remaining = resultSet.Rows.Count - _displayedRows;
        MoreButton.IsVisible = remaining > 0;
        MoreButton.Text = string.Create(CultureInfo.CurrentCulture, $"Afficher plus ({remaining} restantes)");
    }

    private void OnMoreClicked(object? sender, EventArgs e) => AppendRows();

    private int AddRowDefinition()
    {
        TableGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        return TableGrid.RowDefinitions.Count - 1;
    }

    private static Border CreateHeader(QueryResultColumn column)
    {
        var label = CreateLabel(column.Name, "LabelTertiaryStyle");
        ToolTipProperties.SetText(label, $"{column.Name} ({column.TypeName})");
        return CreateBorder(label, "DumpHeaderCellStyle");
    }

    private static Border CreateCell(QueryResultRow row, int column, bool isOpen)
    {
        var text = column < row.Cells.Length ? row.Cells[column] : null;
        if (row.NestedAt(column) is not { } nested)
        {
            var label = CreateLabel(text ?? "null", text is null ? "LabelTertiaryStyle" : "LabelStyle");
            ToolTipProperties.SetText(label, text ?? "null");
            return CreateBorder(label, "DumpCellStyle");
        }

        return CreateBorder(CreateExpander(nested, text, isOpen && !nested.IsRecordLayout()), "DumpCellStyle");
    }

    /// <summary>Sous-tableau cree a la premiere ouverture seulement.</summary>
    private static VerticalStackLayout CreateExpander(QueryResultSet nested, string? summary, bool isOpen)
    {
        var toggle = new Button
        {
            StyleClass = ["Subtle"],
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
        };
        var layout = new VerticalStackLayout { Spacing = 4 };
        layout.Add(toggle);
        NestedTableView? table = null;

        void Show(bool isVisible)
        {
            toggle.Text = $"{(isVisible ? "\u25BE" : "\u25B8")} {summary}";

            if (table is null)
            {
                if (!isVisible)
                    return;

                table = new NestedTableView { ResultSet = nested, HorizontalOptions = LayoutOptions.Start };
                layout.Add(table);
            }

            table.IsVisible = isVisible;
        }

        toggle.Clicked += (_, _) => Show(table is not { IsVisible: true });
        Show(isOpen);
        return layout;
    }

    private static Label CreateLabel(string text, string styleKey)
    {
        var label = new Label
        {
            Text = text,
            MaxLines = 1,
            MaximumWidthRequest = 400,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        label.SetDynamicResource(StyleProperty, styleKey);
        return label;
    }

    private static Border CreateBorder(View content, string styleKey)
    {
        var border = new Border { Content = content };
        border.SetDynamicResource(StyleProperty, styleKey);
        return border;
    }
}
