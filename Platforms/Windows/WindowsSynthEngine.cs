using SynthLearningApp.Core;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace SynthLearningApp.Audio;

public sealed class WindowsSynthEngine : ISynthEngine, IDisposable
{
    private const int SampleRate = 44_100;
    private readonly SemaphoreSlim _updateLock = new(1, 1);
    private readonly List<IRandomAccessStream> _streams = [];
    private SynthSettings _settings = new(Waveform.Sine, 440, .25);
    private MediaPlayer? _player;

    public bool IsPlaying => _player is not null;

    public void Configure(SynthSettings settings)
    {
        _settings = settings.Safe();
        if (IsPlaying) _ = RefreshSourceAsync();
    }

    public async Task StartAsync()
    {
        if (IsPlaying) return;
        _player = new MediaPlayer
        {
            AudioCategory = MediaPlayerAudioCategory.Media,
            AudioDeviceType = MediaPlayerAudioDeviceType.Multimedia,
            IsLoopingEnabled = true,
            AutoPlay = true
        };
        _player.CommandManager.IsEnabled = false;
        await RefreshSourceAsync();
    }

    public Task StopAsync()
    {
        _player?.Pause();
        if (_player is not null) _player.Source = null;
        _player?.Dispose();
        _player = null;
        foreach (var stream in _streams) stream.Dispose();
        _streams.Clear();
        return Task.CompletedTask;
    }

    private async Task RefreshSourceAsync()
    {
        await _updateLock.WaitAsync();
        try
        {
            if (_player is null) return;
            var stream = await CreateWaveStreamAsync(_settings);
            _streams.Add(stream);
            _player.Source = MediaSource.CreateFromStream(stream, "audio/wav");
            _player.Play();
        }
        finally { _updateLock.Release(); }
    }

    private static async Task<InMemoryRandomAccessStream> CreateWaveStreamAsync(SynthSettings settings)
    {
        int sampleCount = SampleRate;
        uint dataSize = (uint)(sampleCount * sizeof(short));
        var stream = new InMemoryRandomAccessStream();
        using var writer = new DataWriter(stream) { ByteOrder = ByteOrder.LittleEndian };

        writer.WriteBytes("RIFF"u8.ToArray()); writer.WriteUInt32(36 + dataSize);
        writer.WriteBytes("WAVEfmt "u8.ToArray()); writer.WriteUInt32(16);
        writer.WriteUInt16(1); writer.WriteUInt16(1); writer.WriteUInt32(SampleRate);
        writer.WriteUInt32(SampleRate * sizeof(short)); writer.WriteUInt16(sizeof(short)); writer.WriteUInt16(16);
        writer.WriteBytes("data"u8.ToArray()); writer.WriteUInt32(dataSize);

        var delay = new double[SampleRate];
        double phase = 0, detunePhase = 0, lfoPhase = 0, filtered = 0;
        int delayWrite = 0;
        uint noiseState = 0x12345678;
        double detuneRatio = Math.Pow(2, settings.DetuneCents / 1200);
        double filterAlpha = 1 - Math.Exp(-2 * Math.PI * settings.FilterCutoffHz / SampleRate);
        int delaySamples = Math.Clamp((int)(settings.DelaySeconds * SampleRate), 1, delay.Length - 1);
        for (int i = 0; i < sampleCount; i++)
        {
            double lfo = Math.Sin(2 * Math.PI * lfoPhase);
            double step = settings.FrequencyHz * Math.Pow(2, lfo * settings.LfoDepth / 12) / SampleRate;
            double tone = (Oscillator.Sample(settings.Waveform, phase) + Oscillator.Sample(settings.Waveform, detunePhase)) * .5;
            noiseState ^= noiseState << 13; noiseState ^= noiseState >> 17; noiseState ^= noiseState << 5;
            double noise = noiseState / (double)uint.MaxValue * 2 - 1;
            double sample = tone * (1 - settings.NoiseMix) + noise * settings.NoiseMix;
            if (settings.Drive > 0) sample = Math.Tanh(sample * (1 + settings.Drive * 8));
            filtered += filterAlpha * (sample - filtered);
            sample = filtered * (1 + settings.Resonance * .35);
            int read = delayWrite - delaySamples; if (read < 0) read += delay.Length;
            double echo = delay[read];
            delay[delayWrite] = sample + echo * settings.DelayFeedback;
            delayWrite = (delayWrite + 1) % delay.Length;
            sample = (sample + echo * .55) * settings.Volume;
            writer.WriteInt16((short)(Math.Clamp(sample, -1, 1) * short.MaxValue * .8));
            phase += step; if (phase >= 1) phase -= Math.Floor(phase);
            detunePhase += step * detuneRatio; if (detunePhase >= 1) detunePhase -= Math.Floor(detunePhase);
            lfoPhase += settings.LfoRateHz / SampleRate; if (lfoPhase >= 1) lfoPhase--;
        }
        await writer.StoreAsync();
        await writer.FlushAsync();
        writer.DetachStream();
        stream.Seek(0);
        return stream;
    }

    public void Dispose()
    {
        StopAsync().GetAwaiter().GetResult();
        _updateLock.Dispose();
    }
}
