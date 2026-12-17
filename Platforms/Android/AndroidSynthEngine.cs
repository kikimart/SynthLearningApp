using Android.Media;
using SynthLearningApp.Core;
namespace SynthLearningApp.Audio;

public sealed class AndroidSynthEngine : ISynthEngine, IDisposable
{
    private const int SampleRate = 44_100;
    private readonly object _gate = new();
    private SynthSettings _settings = new(Waveform.Sine, 440, .25);
    private CancellationTokenSource? _stop;
    private Task? _worker;
    private AudioTrack? _track;
    public bool IsPlaying => _worker is { IsCompleted: false };

    public void Configure(SynthSettings settings) { lock (_gate) _settings = settings.Safe(); }

    public Task StartAsync()
    {
        if (IsPlaying) return Task.CompletedTask;
        int minimum = AudioTrack.GetMinBufferSize(SampleRate, ChannelOut.Mono, Android.Media.Encoding.Pcm16bit);
        if (minimum <= 0) throw new InvalidOperationException("この端末では音声出力を初期化できません。");
        _track = new AudioTrack.Builder()
            .SetAudioAttributes(new AudioAttributes.Builder().SetUsage(AudioUsageKind.Media).SetContentType(AudioContentType.Music).Build())
            .SetAudioFormat(new AudioFormat.Builder().SetEncoding(Android.Media.Encoding.Pcm16bit).SetSampleRate(SampleRate).SetChannelMask(ChannelOut.Mono).Build())
            .SetBufferSizeInBytes(minimum * 2).SetTransferMode(AudioTrackMode.Stream).Build();
        _track.Play();
        _stop = new CancellationTokenSource();
        _worker = Task.Run(() => Render(_track, Math.Max(minimum / 2, 256), _stop.Token));
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        var worker = _worker;
        _stop?.Cancel();
        if (worker is not null) try { await worker.ConfigureAwait(false); } catch (OperationCanceledException) { }
        _track?.Stop(); _track?.Release(); _track?.Dispose();
        _track = null; _worker = null; _stop?.Dispose(); _stop = null;
    }

    private void Render(AudioTrack track, int count, CancellationToken token)
    {
        var buffer = new short[count];
        var delay = new double[SampleRate];
        double phase = 0, detunePhase = 0, lfoPhase = 0, filtered = 0;
        int delayWrite = 0;
        uint noiseState = 0x12345678;
        while (!token.IsCancellationRequested)
        {
            SynthSettings s; lock (_gate) s = _settings;
            double detuneRatio = Math.Pow(2, s.DetuneCents / 1200);
            double filterAlpha = 1 - Math.Exp(-2 * Math.PI * s.FilterCutoffHz / SampleRate);
            int delaySamples = Math.Clamp((int)(s.DelaySeconds * SampleRate), 1, delay.Length - 1);
            for (int i = 0; i < buffer.Length; i++)
            {
                double lfo = Math.Sin(2 * Math.PI * lfoPhase);
                double pitchRatio = Math.Pow(2, lfo * s.LfoDepth / 12);
                double step = s.FrequencyHz * pitchRatio / SampleRate;
                double tone = Oscillator.Sample(s.Waveform, phase);
                double detuned = Oscillator.Sample(s.Waveform, detunePhase);
                noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
                double noise = noiseState / (double)uint.MaxValue * 2 - 1;
                double sample = ((tone + detuned) * .5 * (1 - s.NoiseMix)) + (noise * s.NoiseMix);
                if (s.Drive > 0) sample = Math.Tanh(sample * (1 + s.Drive * 8));
                filtered += filterAlpha * (sample - filtered);
                sample = filtered * (1 + s.Resonance * .35);
                int read = delayWrite - delaySamples; if (read < 0) read += delay.Length;
                double echo = delay[read];
                delay[delayWrite] = sample + echo * s.DelayFeedback;
                delayWrite = (delayWrite + 1) % delay.Length;
                sample = (sample + echo * .55) * s.Volume;
                buffer[i] = (short)(Math.Clamp(sample, -1, 1) * short.MaxValue * .8);
                phase += step; if (phase >= 1) phase -= Math.Floor(phase);
                detunePhase += step * detuneRatio; if (detunePhase >= 1) detunePhase -= Math.Floor(detunePhase);
                lfoPhase += s.LfoRateHz / SampleRate; if (lfoPhase >= 1) lfoPhase--;
            }
            track.Write(buffer, 0, buffer.Length, WriteMode.Blocking);
        }
    }
    public void Dispose() => StopAsync().GetAwaiter().GetResult();
}
