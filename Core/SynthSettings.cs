namespace SynthLearningApp.Core;
public sealed record SynthSettings(
    Waveform Waveform,
    double FrequencyHz,
    double Volume,
    double FilterCutoffHz = 20_000,
    double Resonance = 0,
    double NoiseMix = 0,
    double DetuneCents = 0,
    double LfoRateHz = 0,
    double LfoDepth = 0,
    double DelaySeconds = 0,
    double DelayFeedback = 0,
    double Drive = 0)
{
    public SynthSettings Safe() => this with
    {
        FrequencyHz = Math.Clamp(FrequencyHz, 20, 20_000),
        Volume = Math.Clamp(Volume, 0, 1),
        FilterCutoffHz = Math.Clamp(FilterCutoffHz, 40, 20_000),
        Resonance = Math.Clamp(Resonance, 0, .95),
        NoiseMix = Math.Clamp(NoiseMix, 0, 1),
        DetuneCents = Math.Clamp(DetuneCents, -100, 100),
        LfoRateHz = Math.Clamp(LfoRateHz, 0, 30),
        LfoDepth = Math.Clamp(LfoDepth, 0, 1),
        DelaySeconds = Math.Clamp(DelaySeconds, 0, 1),
        DelayFeedback = Math.Clamp(DelayFeedback, 0, .9),
        Drive = Math.Clamp(Drive, 0, 1)
    };
}
