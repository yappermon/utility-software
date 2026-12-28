using CRUNE.App.Services;
using Microsoft.UI.Xaml;
using System.Threading.Tasks;

namespace CRUNE.App;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        CrashDiagnostic.Reset();
        CrashDiagnostic.Stage("App constructor entry");

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
                CrashDiagnostic.Exception("AppDomain.CurrentDomain.UnhandledException", exception);
            else
                CrashDiagnostic.Stage($"AppDomain.CurrentDomain.UnhandledException non-Exception object: {args.ExceptionObject?.GetType().FullName ?? "null"}");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            CrashDiagnostic.Exception("TaskScheduler.UnobservedTaskException", args.Exception);
        };

        Microsoft.UI.Xaml.Application.Current.UnhandledException += (_, args) =>
        {
            CrashDiagnostic.Exception("Application.Current.UnhandledException", args.Exception);
            // Do not swallow or mark handled: this diagnostic pass must preserve the crash.
        };

        try
        {
            InitializeComponent();
            CrashDiagnostic.Stage("App InitializeComponent completed");
        }
        catch (Exception ex)
        {
            CrashDiagnostic.Stage("App InitializeComponent failed", ex);
            throw;
        }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        CrashDiagnostic.Stage("OnLaunched entry");
        try
        {
            _window = new MainWindow();
            CrashDiagnostic.Stage("OnLaunched MainWindow constructed");
            _window.Activate();
            CrashDiagnostic.Stage("OnLaunched MainWindow activated");
        }
        catch (Exception ex)
        {
            CrashDiagnostic.Stage("OnLaunched failed", ex);
            throw;
        }
    }
}
