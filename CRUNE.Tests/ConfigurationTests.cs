using CRUNE.Core.CameraFlick;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using Xunit;

namespace CRUNE.Tests;

public sealed class HeldInputStateTests
{
    [Fact]
    public void RepeatedKeyDownDoesNotStartAnotherActivation()
    {
        var state = new HeldInputState();
        var key = InputIds.ForKey(65);

        Assert.True(state.TryPress(key));
        Assert.False(state.TryPress(key));
        Assert.True(state.IsHeld(key));
    }

    [Fact]
    public void ReleaseAllowsTheNextPressToActivateAgain()
    {
        var state = new HeldInputState();
        var key = InputIds.ForKey(65);

        Assert.True(state.TryPress(key));
        Assert.True(state.Release(key));
        Assert.False(state.Release(key));
        Assert.True(state.TryPress(key));
    }

    [Fact]
    public void DifferentInputsHaveIndependentHeldStateAndStopClearsIt()
    {
        var state = new HeldInputState();
        var key = InputIds.ForKey(65);
        var mouse = InputIds.ForMouse(MouseButtonId.XButton1);
        state.TryPress(key);
        state.TryPress(mouse);

        Assert.True(state.Release(key));
        Assert.True(state.IsHeld(mouse));

        state.Clear();

        Assert.False(state.IsHeld(mouse));
    }

    [Fact]
    public void MouseAndKeyboardInputIdsCannotCollide()
    {
        var mouseIds = Enum.GetValues<MouseButtonId>().Select(InputIds.ForMouse).ToArray();
        var keyIds = new[] { int.MinValue, -1, 0, 65, 255, int.MaxValue }
            .Select(InputIds.ForKey)
            .ToArray();

        Assert.Equal(mouseIds.Length, mouseIds.Distinct().Count());
        Assert.Empty(mouseIds.Intersect(keyIds));
        Assert.All(keyIds, id => Assert.True((id & 0x8000_0000) != 0));
        Assert.All(mouseIds, id => Assert.True((id & 0x8000_0000) == 0));
    }
}

public sealed class ConfigurationTests
{
    [Fact]
    public void ExistingV7SettingsRoundTripWithoutChangingTheirValues()
    {
        var directory = Directory.CreateTempSubdirectory("crune-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "profiles.ini");
            var source = new BindConfig
            {
                Enabled = true,
                ActiveProfileIndex = 0,
                FlickAngleDegrees = 180,
                FlickRight = true,
                FlickMouseCountsPer360 = 1200
            };
            source.Profiles[0].ClickDelayMs = 30;
            source.Profiles[0].FireDelayMs = 23;
            source.Profiles[0].Bindings[MouseButtonId.XButton2] = BindAction.CameraFlickLeft;
            source.Profiles[0].KeyboardBindings[0x41] = BindAction.DoubleClick;

            var store = new IniConfigurationStore(path);
            store.Save(source);
            var loaded = store.Load().Config;

            Assert.Equal(30, loaded.Profiles[0].ClickDelayMs);
            Assert.Equal(23, loaded.Profiles[0].FireDelayMs);
            Assert.Equal(BindAction.CameraFlickLeft, loaded.Profiles[0].Bindings[MouseButtonId.XButton2]);
            Assert.Equal(BindAction.DoubleClick, loaded.Profiles[0].KeyboardBindings[0x41]);
            Assert.Equal(180, loaded.FlickAngleDegrees);
            Assert.Equal(1200, loaded.FlickMouseCountsPer360);
            Assert.Equal("Profile 4 - Custom", loaded.Profiles[3].Name);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void LegacyCameraFlickAndKeyboardEntriesAreLoaded()
    {
        var directory = Directory.CreateTempSubdirectory("crune-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "profiles.ini");
            File.WriteAllText(path, """
                FlickRight=False
                [Profile0]
                XButton1=CameraFlick
                Keyboard_65=CameraFlickRight
                """);

            var result = new IniConfigurationStore(path).Load();

            Assert.Empty(result.Warnings);
            Assert.False(result.Config.FlickRight);
            Assert.Equal(BindAction.CameraFlick, result.Config.Profiles[0].Bindings[MouseButtonId.XButton1]);
            Assert.Equal(BindAction.CameraFlickRight, result.Config.Profiles[0].KeyboardBindings[65]);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void InvalidLinesAreReportedAndDoNotDiscardValidSettings()
    {
        var directory = Directory.CreateTempSubdirectory("crune-test-");
        try
        {
            var path = Path.Combine(directory.FullName, "profiles.ini");
            File.WriteAllText(path, "FlickAngleDegrees=210\nnot a setting\n[Profile0]\nKeyboard_999=LeftClick\n");

            var result = new IniConfigurationStore(path).Load();

            Assert.Equal(210, result.Config.FlickAngleDegrees);
            Assert.Equal(2, result.Warnings.Count);
        }
        finally
        {
            directory.Delete(true);
        }
    }
}

public sealed class CameraFlickTests
{
    [Theory]
    [InlineData(180, 1200, 600)]
    [InlineData(360, 1200, 1200)]
    [InlineData(30, 1200, 100)]
    [InlineData(181, 1200, 600)]
    public void DistanceUsesSnappedAngleAndFullTurnCounts(int angle, int counts, int expected)
    {
        Assert.Equal(expected, CameraFlickCalculator.CalculateDistance(angle, counts));
    }

    [Fact]
    public void DirectionIsAppliedIndependently()
    {
        Assert.Equal(600, CameraFlickCalculator.CalculateDelta(180, 1200, true));
        Assert.Equal(-600, CameraFlickCalculator.CalculateDelta(180, 1200, false));
    }

    [Fact]
    public void InputsAreBounded()
    {
        Assert.Equal(1, CameraFlickCalculator.CalculateDistance(0, 0));
        Assert.Equal(10000, CameraFlickCalculator.CalculateDistance(900, 10000));
    }
}
