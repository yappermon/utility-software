namespace CRUNE.Core.CameraFlick;

public static class CameraFlickCalculator
{
    public static int CalculateDistance(int angleDegrees, int mouseCountsPer360)
    {
        var angle = Configuration.BindConfig.NormalizeAngle(angleDegrees);
        var counts = Math.Clamp(mouseCountsPer360, 1, 10000);
        return Math.Max(1, (int)((long)counts * angle / 360));
    }

    public static int CalculateDelta(int angleDegrees, int mouseCountsPer360, bool right)
    {
        var distance = CalculateDistance(angleDegrees, mouseCountsPer360);
        return right ? distance : -distance;
    }
}
