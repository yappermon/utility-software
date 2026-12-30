using CRUNE.Core.Configuration;

namespace CRUNE.Core.Input;

public interface IInputEngine : IAsyncDisposable
{
    event Action<bool>? InputSent;
    event Action<Exception>? Error;
    bool IsRunning { get; }
    void SetApplicationWindow(nint handle);
    void UpdateConfiguration(BindConfig config);
    Task StartAsync();
    Task StopAsync();
}
