using System.Runtime.InteropServices;
using CRUNE.App.Windows;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace CRUNE.App;

internal static class Program
{
    private static Mutex? _singleInstance;

    [STAThread]
    private static void Main()
    {
        _singleInstance = new Mutex(true, "CRUNEV8SingleInstanceMutex", out var createdNew);
        if (!createdNew)
        {
            if (!WindowInterop.TryRestoreExisting("CRUNE V8"))
                WindowInterop.ShowMessage(
                    "CRUNE V8 is already running. Use its system-tray icon to reopen the window.",
                    "CRUNE V8");
            _singleInstance.Dispose();
            return;
        }

        ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
        _singleInstance.ReleaseMutex();
        _singleInstance.Dispose();
    }
}
