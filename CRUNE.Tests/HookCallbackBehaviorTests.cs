using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using Xunit;

namespace CRUNE.Tests;

public sealed class HookCallbackBehaviorTests
{
    private delegate nint HookCallbackDelegate(int code, nuint message, nint data);

    [Fact]
    public void MousePressReleaseMoveAndUnboundButtonsFollowBindingRules()
    {
        using var harness = new CallbackHarness();

        Assert.Equal(0, harness.Mouse(NativeInput.MouseMove));
        Assert.Equal(0, harness.Mouse(NativeInput.RightDown));
        Assert.Equal(0, harness.Mouse(NativeInput.RightUp));
        Assert.Equal(1, harness.Mouse(NativeInput.LeftDown));
        Assert.Equal(1, harness.Mouse(NativeInput.LeftDown));
        Assert.Equal(1, harness.Mouse(NativeInput.LeftUp));
        Assert.Equal(0, harness.MouseCallback(-1, NativeInput.LeftDown, harness.MouseData));
    }

    [Fact]
    public void KeyboardPressReleaseAndHeldRepeatsFollowBindingRules()
    {
        using var harness = new CallbackHarness();

        Assert.Equal(1, harness.Key(NativeInput.KeyDown, 0x41));
        Assert.Equal(1, harness.Key(NativeInput.KeyDown, 0x41));
        Assert.Equal(1, harness.Key(NativeInput.KeyDown, 0x41));
        Assert.Equal(1, harness.Key(NativeInput.KeyUp, 0x41));
        Assert.Equal(1, harness.Key(NativeInput.SystemKeyDown, 0x41));
        Assert.Equal(1, harness.Key(NativeInput.SystemKeyUp, 0x41));

        Assert.Equal(0, harness.Key(NativeInput.KeyDown, 0x42));
        Assert.Equal(0, harness.Key(NativeInput.KeyUp, 0x42));
        Assert.Equal(0, harness.KeyboardCallback(-1, NativeInput.KeyDown, harness.KeyboardData));
    }

    [Fact]
    public void InjectedMouseAndKeyboardEventsPassThroughWhenBound()
    {
        using var harness = new CallbackHarness();

        harness.SetMouseExtraInfo(NativeInput.MagicExtraInfo);
        Assert.Equal(0, harness.Mouse(NativeInput.LeftDown));
        harness.SetMouseExtraInfo(0);
        Assert.Equal(1, harness.Mouse(NativeInput.LeftDown));

        harness.SetKeyboardFlags(NativeInput.InjectedKey);
        Assert.Equal(0, harness.Key(NativeInput.KeyDown, 0x41));
        harness.SetKeyboardFlags(0);
        Assert.Equal(1, harness.Key(NativeInput.KeyDown, 0x41));

        harness.SetKeyboardExtraInfo(NativeInput.MagicExtraInfo);
        Assert.Equal(0, harness.Key(NativeInput.KeyDown, 0x41));
        harness.SetKeyboardExtraInfo(0);
        Assert.Equal(1, harness.Key(NativeInput.KeyDown, 0x41));
    }

    [Fact]
    public void ReservedFunctionKeysPassThroughEvenIfBound()
    {
        using var harness = new CallbackHarness();

        Assert.Equal(0, harness.Key(NativeInput.KeyDown, 0x77));
        Assert.Equal(0, harness.Key(NativeInput.KeyUp, 0x77));
        Assert.Equal(0, harness.Key(NativeInput.KeyDown, 0x78));
        Assert.Equal(0, harness.Key(NativeInput.KeyUp, 0x78));
    }

    private sealed class CallbackHarness : IDisposable
    {
        private static readonly int MouseExtraInfoOffset =
            Marshal.OffsetOf<NativeInput.MouseHookData>("ExtraInfo").ToInt32();
        private static readonly int KeyboardFlagsOffset =
            Marshal.OffsetOf<NativeInput.KeyboardHookData>("Flags").ToInt32();
        private static readonly int KeyboardExtraInfoOffset =
            Marshal.OffsetOf<NativeInput.KeyboardHookData>("ExtraInfo").ToInt32();

        private readonly InputRemappingService _service = new();

        public CallbackHarness()
        {
            var config = new BindConfig();
            config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.Disabled;
            config.Profiles[0].KeyboardBindings[0x41] = BindAction.Disabled;
            config.Profiles[0].KeyboardBindings[0x77] = BindAction.Disabled;
            config.Profiles[0].KeyboardBindings[0x78] = BindAction.Disabled;
            _service.UpdateConfiguration(config);

            MouseData = Marshal.AllocHGlobal(64);
            KeyboardData = Marshal.AllocHGlobal(64);
            Marshal.Copy(new byte[64], 0, MouseData, 64);
            Marshal.Copy(new byte[64], 0, KeyboardData, 64);
            MouseCallback = CreateDelegate<HookCallbackDelegate>(_service, "ProcessMouseCallback");
            KeyboardCallback = CreateDelegate<HookCallbackDelegate>(_service, "ProcessKeyboardCallback");
        }

        public IntPtr MouseData { get; }
        public IntPtr KeyboardData { get; }
        public HookCallbackDelegate MouseCallback { get; }
        public HookCallbackDelegate KeyboardCallback { get; }

        public nint Mouse(int message) => MouseCallback(0, (nuint)message, MouseData);

        public nint Key(int message, int virtualKey)
        {
            Marshal.WriteInt32(KeyboardData, 0, virtualKey);
            return KeyboardCallback(0, (nuint)message, KeyboardData);
        }

        public void SetMouseExtraInfo(ulong value) =>
            Marshal.WriteInt64(MouseData, MouseExtraInfoOffset, unchecked((long)value));

        public void SetKeyboardFlags(uint value) =>
            Marshal.WriteInt32(KeyboardData, KeyboardFlagsOffset, unchecked((int)value));

        public void SetKeyboardExtraInfo(ulong value) =>
            Marshal.WriteInt64(KeyboardData, KeyboardExtraInfoOffset, unchecked((long)value));

        public void Dispose()
        {
            Marshal.FreeHGlobal(MouseData);
            Marshal.FreeHGlobal(KeyboardData);
        }

        private static T CreateDelegate<T>(object target, string methodName) where T : Delegate
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(target.GetType().FullName, methodName);
            try
            {
                return (T)Delegate.CreateDelegate(typeof(T), target, method);
            }
            catch (ArgumentException)
            {
                var invoke = typeof(T).GetMethod("Invoke")!;
                var parameters = invoke.GetParameters()
                    .Select(parameter => Expression.Parameter(parameter.ParameterType, parameter.Name))
                    .ToArray();
                var call = Expression.Call(Expression.Constant(target), method, parameters);
                return Expression.Lambda<T>(call, parameters).Compile();
            }
        }
    }
}
