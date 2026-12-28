using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace CRUNE.App.Services;

/// <summary>Resolves colours from the active application theme dictionary.</summary>
public static class ThemePalette
{
    public static Color GetColor(string brushKey, ElementTheme theme)
    {
        try
        {
            var resources = Application.Current.Resources;
            var themeKey = theme == ElementTheme.Light ? "Light" : "Default";
            if (resources.ThemeDictionaries.ContainsKey(themeKey) &&
                resources.ThemeDictionaries[themeKey] is ResourceDictionary dictionary)
            {
                if (dictionary.ContainsKey(brushKey))
                {
                    var resource = dictionary[brushKey];
                    if (resource is SolidColorBrush solidBrush)
                        return solidBrush.Color;
                    if (resource is Color color)
                        return color;
                }
            }

            if (resources.ContainsKey(brushKey))
            {
                var resource = resources[brushKey];
                if (resource is SolidColorBrush solidBrush)
                    return solidBrush.Color;
                if (resource is Color color)
                    return color;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException)
        {
            // Fall through to the readable defaults below.
        }

        return theme == ElementTheme.Light ? Colors.Black : Colors.White;
    }
}
