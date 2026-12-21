using Fluentia.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Querify.WinUI;

/// <summary>Provisoire : Fluentia 1.2.3 n'a pas de build Windows, son padding n'atteint pas le ComboBox.</summary>
internal static class PickerPadding
{
    // Clé que Fluentia rafraîchit quand le padding change.
    private const string MapperKey = "FluentiaHorizontalPadding";

    public static void Register() =>
        PickerHandler.Mapper.AppendToMapping(MapperKey, (handler, view) =>
        {
            if (view is Picker picker && picker.IsSet(FluentPicker.PaddingProperty))
                handler.PlatformView.Padding = ((Thickness)picker.GetValue(FluentPicker.PaddingProperty)).ToPlatform();
        });
}
