using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AlterEgo.Services;

public sealed class CharacterImageConverter : IValueConverter
{
    public object? Convert(
        object value, Type targetType,
        object parameter, CultureInfo culture)
    {
        try
        {
            if (value is string id &&
                parameter is string kind)
                return CharacterImageService.Load(id, kind);
        }
        catch
        {
            return null;
        }

        return null;
    }

    public object ConvertBack(
        object value, Type targetType,
        object parameter, CultureInfo culture)
        => Binding.DoNothing;
}