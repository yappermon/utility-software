using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CRUNE.Core.Windows;

public static class WindowsSystemSettings
{
    private const uint GetScrollLines = 0x0068;
    private const uint SetScrollLines = 0x0069;
    private const uint GetMouseSpeed = 0x0070;
    private const uint SetMouseSpeed = 0x0071;
    private const uint GetMouse = 0x0003;
    private const uint SetMouse = 0x0004;
    private const uint UpdateIniFile = 0x01;
    private const uint SendChange = 0x02;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, ref int value, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, nint value, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, [In, Out] int[] value, uint flags);

    public static int ReadMouseSpeed()
    {
        var value = 10;
        Ensure(SystemParametersInfo(GetMouseSpeed, 0, ref value, 0), "read mouse speed");
        return Math.Clamp(value, 1, 20);
    }

    public static void WriteMouseSpeed(int value)
    {
        value = Math.Clamp(value, 1, 20);
        Ensure(SystemParametersInfo(SetMouseSpeed, 0, (nint)value, UpdateIniFile | SendChange), "set mouse speed");
    }

    public static int ReadScrollLines()
    {
        var value = 3;
        Ensure(SystemParametersInfo(GetScrollLines, 0, ref value, 0), "read scroll speed");
        return Math.Clamp(value, 1, 10);
    }

    public static void WriteScrollLines(int value)
    {
        value = Math.Clamp(value, 1, 10);
        Ensure(SystemParametersInfo(SetScrollLines, (uint)value, 0, UpdateIniFile | SendChange), "set scroll speed");
    }

    public static bool ReadEnhancePointerPrecision()
    {
        var values = new int[3];
        Ensure(SystemParametersInfo(GetMouse, 0, values, 0), "read pointer precision");
        return values[2] != 0;
    }

    public static void WriteEnhancePointerPrecision(bool enabled)
    {
        var values = new int[3];
        Ensure(SystemParametersInfo(GetMouse, 0, values, 0), "read pointer precision before updating it");
        values[2] = enabled ? 1 : 0;
        Ensure(SystemParametersInfo(SetMouse, 0, values, UpdateIniFile | SendChange), "set pointer precision");
    }

    private static void Ensure(bool succeeded, string operation)
    {
        if (!succeeded)
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not {operation}.");
    }
}
