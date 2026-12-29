using CRUNE.Core.Configuration;
using Xunit;

namespace CRUNE.Tests;

public sealed class UiSettingsStoreTests
{
    [Fact]
    public void MissingFileDefaultsToSystem()
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            var store = new UiSettingsStore(Path.Combine(directory.FullName, "missing", "ui-settings.json"));
            Assert.Equal(UiTheme.System, store.Load());
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Theory]
    [InlineData(UiTheme.System)]
    [InlineData(UiTheme.Light)]
    [InlineData(UiTheme.Dark)]
    public void ThemeRoundTripsThroughJson(UiTheme theme)
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "nested", "ui-settings.json");
            var store = new UiSettingsStore(path);

            Assert.True(store.TrySave(theme));
            Assert.True(File.Exists(path));
            Assert.Equal(theme, new UiSettingsStore(path).Load());
            Assert.DoesNotContain("profiles.ini", store.Path, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"theme\":5}")]
    [InlineData("{\"theme\":\"Neon\"}")]
    [InlineData("{\"theme\":null}")]
    [InlineData("{\"other\":\"Dark\"}")]
    public void InvalidOrMissingThemeFallsBackToSystem(string content)
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "ui-settings.json");
            File.WriteAllText(path, content);

            Assert.Equal(UiTheme.System, new UiSettingsStore(path).Load());
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void ThemeNamesAreReadCaseInsensitivelyAndNumbersAreNotAccepted()
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "ui-settings.json");
            File.WriteAllText(path, "{\"theme\":\"dark\"}");
            Assert.Equal(UiTheme.Dark, new UiSettingsStore(path).Load());

            File.WriteAllText(path, "{\"theme\":\"2\"}");
            Assert.Equal(UiTheme.System, new UiSettingsStore(path).Load());
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void UndefinedThemeSavesAsSystem()
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "ui-settings.json");
            var store = new UiSettingsStore(path);

            Assert.True(store.TrySave((UiTheme)99));
            Assert.Equal(UiTheme.System, store.Load());
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void UnwritableDestinationReturnsFalseInsteadOfThrowing()
    {
        var directory = Directory.CreateTempSubdirectory("crune-ui-test-");
        try
        {
            // The target path is an existing directory, so the atomic move cannot succeed.
            var store = new UiSettingsStore(directory.FullName);

            Assert.False(store.TrySave(UiTheme.Dark));
            Assert.Equal(UiTheme.System, store.Load());
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void DefaultPathIsUnderLocalAppDataCrune()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CRUNE",
            "ui-settings.json");

        Assert.Equal(expected, UiSettingsStore.DefaultPath);
        Assert.Equal(expected, new UiSettingsStore().Path);
    }
}
