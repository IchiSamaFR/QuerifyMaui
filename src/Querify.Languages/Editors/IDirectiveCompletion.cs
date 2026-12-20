namespace Querify.Languages.Editors;

/// <summary>Service d'éditeur qui complète les directives « //#: » (ou le raccourci « #: ») d'un script (packages NuGet).</summary>
public interface IDirectiveCompletion
{
    /// <summary>
    /// Début du texte de la directive sous le curseur (après « //#: », ou sur le « # » du raccourci « #: »), ou null hors directive. Toute la directive
    /// est remplacée par la suggestion choisie : points, « @ » et espaces n'y coupent pas le mot.
    /// </summary>
    int? FindDirectiveStart(string code, int position);
}
