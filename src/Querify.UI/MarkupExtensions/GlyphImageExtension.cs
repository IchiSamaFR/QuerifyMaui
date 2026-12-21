namespace Querify.UI.MarkupExtensions;

/// <summary>
/// Produit un <see cref="FontImageSource"/> MaterialRounded utilisable dans un <c>Setter</c> de style,
/// la ou l'extension d'image d'une librairie d'icones leve une exception.
/// </summary>
[AcceptEmptyServiceProvider]
public sealed class GlyphImageExtension : IMarkupExtension<ImageSource>
{
    /// <summary>Glyphe a afficher, par exemple <c>{x:Static icons:MaterialRounded.Save}</c>.</summary>
    public string? Glyph { get; set; }

    /// <summary>Taille de l'icone (16 par defaut).</summary>
    public double IconSize { get; set; } = 16d;

    /// <summary>Couleur de l'icone ; a defaut, noir ou blanc selon le theme courant.</summary>
    public Color? IconColor { get; set; }

    public ImageSource ProvideValue(IServiceProvider serviceProvider)
        => new FontImageSource
        {
            FontFamily = "MaterialRounded",
            Glyph = Glyph ?? string.Empty,
            Size = IconSize,
            Color = IconColor ?? (Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black),
        };

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
