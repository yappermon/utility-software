using System.Globalization;
using System.Text;
using System.Text.Json;

namespace CRUNE.Core.Configuration;

public enum UiTheme
{
    System = 0,
    Light = 1,
    Dark = 2
}

/// <summary>
/// Stores UI-only preferences separately from profiles.ini so the V7/V8-compatible
/// profile format is never changed. Missing, unreadable, or invalid data falls back
/// to the System theme.
/// </summary>
public sealed class UiSettingsStore(string? path = null)
{
    private const string ThemeProperty = "theme";

    public string Path { get; } = path ?? DefaultPath;

    public static string DefaultPath =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRUNE", "ui-settings.json");

    public UiTheme Load()
    {
        try
        {
            if (!File.Exists(Path))
                return UiTheme.System;

            using var stream = File.OpenRead(Path);
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(ThemeProperty, out var themeElement) ||
                themeElement.ValueKind != JsonValueKind.String)
                return UiTheme.System;

            return TryParseTheme(themeElement.GetString(), out var theme) ? theme : UiTheme.System;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or
            NotSupportedException or System.Security.SecurityException or ArgumentException)
        {
            return UiTheme.System;
        }
    }

    public bool TrySave(UiTheme theme)
    {
        if (!Enum.IsDefined(theme))
            theme = UiTheme.System;

        try
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var temporary = Path + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp";
            try
            {
                var json = JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    [ThemeProperty] = theme.ToString()
                });
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                File.Move(temporary, Path, true);
            }
            catch
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
                throw;
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            NotSupportedException or System.Security.SecurityException or ArgumentException)
        {
            return false;
        }
    }

    private static bool TryParseTheme(string? value, out UiTheme theme)
    {
        foreach (var candidate in Enum.GetValues<UiTheme>())
        {
            if (string.Equals(candidate.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                theme = candidate;
                return true;
            }
        }

        theme = UiTheme.System;
        return false;
    }
}
