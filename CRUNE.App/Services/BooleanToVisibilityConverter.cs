using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace CRUNE.App.Services;

/// <summary>
/// Converts a boolean to Visibility. Pass "Invert" as the converter parameter to
/// show an element when the bound value is false.
/// </summary>
public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var flag = value is bool boolean && boolean;
        if (parameter is string text &&
            string.Equals(text, "Invert", StringComparison.OrdinalIgnoreCase))
            flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
