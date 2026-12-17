using SynthLearningApp.Core;
namespace SynthLearningApp.Audio;
public interface ISynthEngine
{
    bool IsPlaying { get; }
    void Configure(SynthSettings settings);
    Task StartAsync();
    Task StopAsync();
}
