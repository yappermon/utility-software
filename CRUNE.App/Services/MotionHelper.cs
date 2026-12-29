using Windows.UI.ViewManagement;

namespace CRUNE.App.Services;

/// <summary>Checks the system animation preference so custom motion can be skipped.</summary>
public static class MotionHelper
{
    public static bool AnimationsEnabled
    {
        get
        {
            try
            {
                return new UISettings().AnimationsEnabled;
            }
            catch
            {
                return true;
            }
        }
    }
}
