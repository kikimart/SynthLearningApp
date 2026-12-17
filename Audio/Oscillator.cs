using SynthLearningApp.Core;
namespace SynthLearningApp.Audio;
public static class Oscillator
{
    public static double Sample(Waveform waveform, double phase) => waveform switch
    {
        Waveform.Sine => Math.Sin(2 * Math.PI * phase),
        Waveform.Square => phase < .5 ? 1 : -1,
        Waveform.Sawtooth => 2 * phase - 1,
        Waveform.Triangle => 1 - 4 * Math.Abs(phase - .5),
        _ => 0
    };
}
