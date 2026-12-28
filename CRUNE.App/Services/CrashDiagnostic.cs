using System.Runtime.InteropServices;

namespace CRUNE.App.Services;

/// <summary>
/// Temporary diagnostic logging for the M3 startup-crash investigation.
/// This type must not change application behavior or swallow exceptions.
/// </summary>
internal static class CrashDiagnostic
{
    private static readonly object Sync = new();
    private static readonly string DirectoryPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRUNE");

    public static readonly string LogPath = Path.Combine(DirectoryPath, "crune-diagnostic.log");

    public static void Reset()
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(LogPath, $"[{DateTimeOffset.Now:O}] diagnostic session started{Environment.NewLine}");
        }
        catch
        {
            // Diagnostics must never add a second crash mode.
        }
    }

    public static void Stage(string stage, Exception? exception = null)
    {
        if (exception is null)
        {
            Write($"STAGE {stage}");
            return;
        }

        Write($"STAGE {stage} EXCEPTION{Environment.NewLine}{FormatException(exception)}");
    }

    public static void Exception(string source, Exception exception)
    {
        Write($"EXCEPTION SOURCE={source}{Environment.NewLine}{FormatException(exception)}");
    }

    private static string FormatException(Exception exception)
    {
        var hresult = 0;
        try { hresult = exception.HResult; }
        catch { }

        var text = $"Timestamp={DateTimeOffset.Now:O}{Environment.NewLine}";
        text += $"Type={exception.GetType().FullName}{Environment.NewLine}";
        text += $"Message={exception.Message}{Environment.NewLine}";
        text += $"HRESULT=0x{hresult:X8}{Environment.NewLine}";
        text += $"ToString={exception}{Environment.NewLine}";

        Exception? inner = exception.InnerException;
        var depth = 1;
        while (inner is not null)
        {
            var innerHresult = 0;
            try { innerHresult = inner.HResult; } catch { }
            text += $"Inner[{depth}] Type={inner.GetType().FullName}{Environment.NewLine}";
            text += $"Inner[{depth}] Message={inner.Message}{Environment.NewLine}";
            text += $"Inner[{depth}] HRESULT=0x{innerHresult:X8}{Environment.NewLine}";
            text += $"Inner[{depth}] ToString={inner}{Environment.NewLine}";
            inner = inner.InnerException;
            depth++;
        }

        return text;
    }

    private static void Write(string text)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(DirectoryPath);
                using var stream = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.Read);
                using var writer = new StreamWriter(stream) { AutoFlush = true };
                writer.Write(text);
                if (!text.EndsWith(Environment.NewLine, StringComparison.Ordinal))
                    writer.WriteLine();
            }
        }
        catch
        {
            // Logging failures must never alter app behavior.
        }
    }
}
