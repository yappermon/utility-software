using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using Xunit;

namespace CRUNE.Tests;

public sealed class InputEngineContractTests
{
    [Fact]
    public async Task InputRemappingServiceSatisfiesIInputEngineContract()
    {
        await using IInputEngine engine = new InputRemappingService();
        Action<bool> inputSent = _ => { };
        Action<Exception> error = _ => { };
        engine.InputSent += inputSent;
        engine.Error += error;
        try
        {
            engine.SetApplicationWindow(0);
            engine.UpdateConfiguration(new BindConfig());
            Assert.False(engine.IsRunning);
        }
        finally
        {
            engine.InputSent -= inputSent;
            engine.Error -= error;
        }
    }
}
