using System.Globalization;

namespace Querify.Converters;

/// <summary>Taille en octets affichee en o, Ko, Mo ou Go.</summary>
public sealed class ByteSizeConverter : IValueConverter
{
    private static readonly string[] Units = ["o", "Ko", "Mo", "Go"];

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not long bytes)
            return value?.ToString();

        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0
            ? string.Create(culture, $"{bytes} {Units[0]}")
            : string.Create(culture, $"{size:0.#} {Units[unit]}");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
