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
            if (FindThemeDictionary(resources, themeKey) is { } dictionary &&
                dictionary.ContainsKey(brushKey) &&
                TryGetColor(dictionary[brushKey], out var themeColor))
                return themeColor;

            if (FindResource(resources, brushKey) is { } resource && TryGetColor(resource, out var resourceColor))
                return resourceColor;
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException)
        {
            // Fall through to the readable defaults below.
        }

        return theme == ElementTheme.Light ? Colors.Black : Colors.White;
    }

    private static ResourceDictionary? FindThemeDictionary(ResourceDictionary dictionary, string key)
    {
        if (dictionary.ThemeDictionaries.ContainsKey(key) &&
            dictionary.ThemeDictionaries[key] is ResourceDictionary themeDictionary)
            return themeDictionary;

        foreach (var merged in dictionary.MergedDictionaries)
        {
            if (FindThemeDictionary(merged, key) is { } found)
                return found;
        }

        return null;
    }

    private static object? FindResource(ResourceDictionary dictionary, string key)
    {
        if (dictionary.ContainsKey(key))
            return dictionary[key];

        foreach (var merged in dictionary.MergedDictionaries)
        {
            if (FindResource(merged, key) is { } found)
                return found;
        }

        return null;
    }

    private static bool TryGetColor(object? resource, out Color color)
    {
        if (resource is SolidColorBrush solidBrush)
        {
            color = solidBrush.Color;
            return true;
        }

        if (resource is Color value)
        {
            color = value;
            return true;
        }

        color = default;
        return false;
    }
}
