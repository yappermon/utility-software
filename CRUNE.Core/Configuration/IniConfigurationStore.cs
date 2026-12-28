using System.Globalization;
using System.Text;

namespace CRUNE.Core.Configuration;

public sealed record ConfigLoadResult(BindConfig Config, IReadOnlyList<string> Warnings);

public sealed class IniConfigurationStore(string? path = null)
{
    public string Path { get; } = path ?? BindConfig.DefaultPath;

    public ConfigLoadResult Load()
    {
        var config = new BindConfig();
        if (!File.Exists(Path))
            return new ConfigLoadResult(config, []);

        var warnings = new List<string>();
        try
        {
            var section = -1;
            foreach (var raw in File.ReadLines(Path, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                if (line.StartsWith("[Profile", StringComparison.OrdinalIgnoreCase) && line.EndsWith(']'))
                {
                    section = int.TryParse(line.AsSpan(8, line.Length - 9), out var index) && index is >= 0 and < 4
                        ? index
                        : -1;
                    continue;
                }

                var delimiter = line.IndexOf('=');
                if (delimiter <= 0)
                {
                    warnings.Add($"Ignored malformed setting: {line}");
                    continue;
                }

                var key = line[..delimiter].Trim();
                var value = line[(delimiter + 1)..].Trim();
                if (section < 0)
                    ReadGlobal(config, key, value, warnings);
                else
                    ReadProfile(config.Profiles[section], key, value, warnings);
            }
        }
        catch (IOException ex)
        {
            throw new InvalidOperationException($"Could not read CRUNE settings at '{Path}'.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new InvalidOperationException($"Access to CRUNE settings at '{Path}' was denied.", ex);
        }

        config.Normalize();
        return new ConfigLoadResult(config, warnings);
    }

    public void Save(BindConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var snapshot = config.Copy();
        snapshot.Normalize();
        var directory = System.IO.Path.GetDirectoryName(Path)
            ?? throw new InvalidOperationException($"Settings path '{Path}' has no parent directory.");
        Directory.CreateDirectory(directory);
        var temporary = Path + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp";
        try
        {
            File.WriteAllLines(temporary, Serialize(snapshot), new UTF8Encoding(false));
            File.Move(temporary, Path, true);
        }
        catch
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
            throw;
        }
    }

    private static IEnumerable<string> Serialize(BindConfig config)
    {
        yield return "# CRUNE Profiles";
        yield return $"Enabled={config.Enabled}";
        yield return $"ActiveProfileIndex={config.ActiveProfileIndex}";
        yield return $"FlickAngleDegrees={config.FlickAngleDegrees}";
        yield return $"FlickRight={config.FlickRight}";
        yield return $"FlickMouseCountsPer360={config.FlickMouseCountsPer360}";

        for (var i = 0; i < 4; i++)
        {
            var profile = config.Profiles[i];
            yield return "";
            yield return $"[Profile{i}]";
            yield return $"Name={profile.Name}";
            yield return $"ClickDelayMs={profile.ClickDelayMs}";
            yield return $"FireDelayMs={profile.FireDelayMs}";
            foreach (var (button, action) in profile.Bindings.OrderBy(entry => entry.Key))
                yield return $"{button}={action}";
            foreach (var (key, action) in profile.KeyboardBindings.OrderBy(entry => entry.Key))
                yield return $"Keyboard_{key}={action}";
        }
    }

    private static void ReadGlobal(BindConfig config, string key, string value, ICollection<string> warnings)
    {
        switch (key)
        {
            case "Enabled" when bool.TryParse(value, out var enabled):
                config.Enabled = enabled;
                break;
            case "ActiveProfileIndex" when int.TryParse(value, out var profile):
                config.ActiveProfileIndex = Math.Clamp(profile, 0, 3);
                break;
            case "FlickAngleDegrees" when int.TryParse(value, out var angle):
                config.FlickAngleDegrees = BindConfig.NormalizeAngle(angle);
                break;
            case "FlickRight" when bool.TryParse(value, out var right):
                config.FlickRight = right;
                break;
            case "FlickMouseCountsPer360" when int.TryParse(value, out var counts):
                config.FlickMouseCountsPer360 = Math.Clamp(counts, 1, 10000);
                break;
            default:
                warnings.Add($"Ignored unknown or invalid setting: {key}");
                break;
        }
    }

    private static void ReadProfile(MouseProfile profile, string key, string value, ICollection<string> warnings)
    {
        if (key == "Name")
        {
            profile.Name = value;
            return;
        }

        if (key == "ClickDelayMs" && int.TryParse(value, out var clickDelay))
        {
            profile.ClickDelayMs = Math.Clamp(clickDelay, 1, 200);
            return;
        }

        if (key == "FireDelayMs" && int.TryParse(value, out var fireDelay))
        {
            profile.FireDelayMs = Math.Clamp(fireDelay, 1, 200);
            return;
        }

        if (key.StartsWith("Keyboard_", StringComparison.OrdinalIgnoreCase))
        {
            if (int.TryParse(key.AsSpan(9), out var virtualKey) && virtualKey is >= 0 and <= 255 &&
                Enum.TryParse<BindAction>(value, true, out var keyboardAction))
            {
                profile.KeyboardBindings[virtualKey] = keyboardAction;
                return;
            }
            warnings.Add($"Ignored invalid keyboard binding: {key}");
            return;
        }

        if (Enum.TryParse<MouseButtonId>(key, true, out var button) &&
            Enum.TryParse<BindAction>(value, true, out var mouseAction))
        {
            profile.Bindings[button] = mouseAction;
            return;
        }

        warnings.Add($"Ignored unknown or invalid profile setting: {key}");
    }
}
