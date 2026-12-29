using Windows.UI.ViewManagement;

namespace CRUNE.App.Services;

/// <summary>Checks the system animation preference so custom motion can be skipped.</summary>
public static class MotionHelper
{
    private static readonly UISettings Settings = new();

    public static bool AnimationsEnabled
    {
        get
        {
            try
            {
                return Settings.AnimationsEnabled;
            }
            catch
            {
                return true;
            }
        }
    }
}
