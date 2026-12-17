using SynthLearningApp.Audio;
using SynthLearningApp.Core;

namespace SynthLearningApp;

public partial class SynthStudioPage : ContentPage
{
    private readonly ISynthEngine _synth;
    private CancellationTokenSource? _performance;
    private bool _drone;
    private double _envelopeLevel = .65;

    public SynthStudioPage(ISynthEngine synth)
    {
        _synth = synth;
        InitializeComponent();
        UpdateLabels();
    }

    private SynthSettings Patch(double? frequency = null, double? volume = null) => new(
        (Waveform)Math.Max(0, WaveformPicker.SelectedIndex), frequency ?? PitchSlider.Value, volume ?? _envelopeLevel,
        CutoffSlider.Value, ResonanceSlider.Value, NoiseSlider.Value, DetuneSlider.Value,
        LfoRateSlider.Value, LfoDepthSlider.Value, DelaySlider.Value, FeedbackSlider.Value, DriveSlider.Value);

    private void OnPatchChanged(object? sender, EventArgs e)
    {
        if (PitchSlider is null) return;
        UpdateLabels();
        if (_synth.IsPlaying) _synth.Configure(Patch());
    }

    private void UpdateLabels()
    {
        PitchLabel.Text = $"{PitchSlider.Value:0} Hz"; DetuneLabel.Text = $"{DetuneSlider.Value:+0;-0;0} cent"; NoiseLabel.Text = $"{NoiseSlider.Value:P0}";
        CutoffLabel.Text = $"{CutoffSlider.Value:0} Hz"; ResonanceLabel.Text = $"{ResonanceSlider.Value:P0}"; DriveLabel.Text = $"{DriveSlider.Value:P0}";
        AttackLabel.Text = $"{AttackSlider.Value:0.00} s"; DecayLabel.Text = $"{DecaySlider.Value:0.00} s"; SustainLabel.Text = $"{SustainSlider.Value:P0}"; ReleaseLabel.Text = $"{ReleaseSlider.Value:0.00} s";
        LfoRateLabel.Text = $"{LfoRateSlider.Value:0.0} Hz"; LfoDepthLabel.Text = $"{LfoDepthSlider.Value:P0}"; DelayLabel.Text = $"{DelaySlider.Value:0.00} s"; FeedbackLabel.Text = $"{FeedbackSlider.Value:P0}"; TempoLabel.Text = $"{TempoSlider.Value:0} BPM";
    }

    private async void OnDroneClicked(object? sender, EventArgs e)
    {
        if (_drone) { await StopPerformanceAsync(); return; }
        CancelPerformance(); _drone = true; _envelopeLevel = SustainSlider.Value * .6;
        _synth.Configure(Patch()); await _synth.StartAsync();
        DroneButton.Text = "■ DRONE STOP"; StudioStatusLabel.Text = "DRONE再生中 — 操作はリアルタイムに反映されます";
    }

    private async void OnNoteClicked(object? sender, EventArgs e)
    {
        CancelPerformance(); _performance = new CancellationTokenSource();
        try
        {
            await _synth.StopAsync(); _synth.Configure(Patch(volume: 0)); await _synth.StartAsync();
            StudioStatusLabel.Text = "ADSR演奏中";
            await RampAsync(0, .65, AttackSlider.Value, _performance.Token);
            await RampAsync(.65, SustainSlider.Value * .65, DecaySlider.Value, _performance.Token);
            await Task.Delay(700, _performance.Token);
            await RampAsync(SustainSlider.Value * .65, 0, ReleaseSlider.Value, _performance.Token);
        }
        catch (OperationCanceledException) { }
        finally { await _synth.StopAsync(); StudioStatusLabel.Text = "停止中"; }
    }

    private async void OnSequenceClicked(object? sender, EventArgs e)
    {
        CancelPerformance(); _performance = new CancellationTokenSource(); SequenceButton.IsEnabled = false;
        int[] notes = [0, 3, 7, 10, 12, 10, 7, 3];
        try
        {
            await _synth.StopAsync(); await _synth.StartAsync();
            for (int bar = 0; bar < 4; bar++) for (int step = 0; step < notes.Length; step++)
            {
                _performance.Token.ThrowIfCancellationRequested();
                double frequency = PitchSlider.Value * Math.Pow(2, notes[step] / 12d);
                _envelopeLevel = SustainSlider.Value * .55; _synth.Configure(Patch(frequency));
                StudioStatusLabel.Text = $"SEQUENCE  Bar {bar + 1}/4  Step {step + 1}/8";
                await Task.Delay(TimeSpan.FromSeconds(60 / TempoSlider.Value / 2), _performance.Token);
            }
        }
        catch (OperationCanceledException) { }
        finally { await _synth.StopAsync(); SequenceButton.IsEnabled = true; StudioStatusLabel.Text = "停止中"; }
    }

    private async Task RampAsync(double from, double to, double seconds, CancellationToken token)
    {
        int steps = Math.Max(1, (int)(seconds * 40));
        for (int i = 1; i <= steps; i++) { token.ThrowIfCancellationRequested(); _envelopeLevel = from + (to - from) * i / steps; _synth.Configure(Patch()); await Task.Delay(TimeSpan.FromSeconds(seconds / steps), token); }
    }

    private void CancelPerformance() { _performance?.Cancel(); _performance?.Dispose(); _performance = null; _drone = false; DroneButton.Text = "▶ DRONE START"; }
    private async Task StopPerformanceAsync() { CancelPerformance(); await _synth.StopAsync(); StudioStatusLabel.Text = "停止中"; }
    protected override void OnDisappearing() { CancelPerformance(); _ = _synth.StopAsync(); base.OnDisappearing(); }
}
