using SynthLearningApp.Audio;
using SynthLearningApp.Core;

namespace SynthLearningApp;

public partial class Lesson2Page : ContentPage
{
    private readonly ISynthEngine _synth;
    private readonly LessonCatalogPage _catalogPage;
    private CancellationTokenSource? _playbackCancellation;

    public Lesson2Page(ISynthEngine synth, LessonCatalogPage catalogPage)
    {
        _synth = synth;
        _catalogPage = catalogPage;
        InitializeComponent();
    }

    private void OnEnvelopeChanged(object? sender, ValueChangedEventArgs e)
    {
        if (AttackSlider is null || DecaySlider is null || SustainSlider is null || ReleaseSlider is null)
            return;

        AttackValueLabel.Text = $"{AttackSlider.Value:0.00} 秒";
        DecayValueLabel.Text = $"{DecaySlider.Value:0.00} 秒";
        SustainValueLabel.Text = $"{SustainSlider.Value:P0}";
        ReleaseValueLabel.Text = $"{ReleaseSlider.Value:0.00} 秒";

        string attack = AttackSlider.Value < 0.25 ? "すばやく" : AttackSlider.Value < 1 ? "なめらかに" : "ゆっくり";
        string release = ReleaseSlider.Value < 0.3 ? "すぐ消える" : ReleaseSlider.Value < 1.5 ? "ゆっくり消える" : "長い余韻が残る";
        EnvelopeSummaryLabel.Text = $"{attack}立ち上がり、{SustainSlider.Value:P0}で持続し、{release}音です。";
    }

    private async void OnPlayEnvelopeClicked(object? sender, EventArgs e)
    {
        _playbackCancellation?.Cancel();
        _playbackCancellation?.Dispose();
        _playbackCancellation = new CancellationTokenSource();
        CancellationToken token = _playbackCancellation.Token;

        PlayEnvelopeButton.IsEnabled = false;
        try
        {
            double attack = AttackSlider.Value;
            double decay = DecaySlider.Value;
            double sustain = SustainSlider.Value;
            double release = ReleaseSlider.Value;

            _synth.Configure(new SynthSettings(Waveform.Sine, 440, 0));
            await _synth.StartAsync();

            PlaybackStatusLabel.Text = "Attack：音が立ち上がっています";
            await ChangeVolumeAsync(0, 0.8, attack, token);
            PlaybackStatusLabel.Text = "Decay：持続音量まで下がっています";
            await ChangeVolumeAsync(0.8, sustain * 0.8, decay, token);
            PlaybackStatusLabel.Text = "Sustain：設定した音量を保っています";
            await Task.Delay(TimeSpan.FromSeconds(1.2), token);
            PlaybackStatusLabel.Text = "Release：余韻が消えています";
            await ChangeVolumeAsync(sustain * 0.8, 0, release, token);
            PlaybackStatusLabel.Text = "停止中：設定を変えて聴き比べよう";
        }
        catch (OperationCanceledException)
        {
            PlaybackStatusLabel.Text = "停止中";
        }
        catch (Exception ex)
        {
            PlaybackStatusLabel.Text = "再生できませんでした";
            await DisplayAlert("再生できませんでした", ex.Message, "OK");
        }
        finally
        {
            await _synth.StopAsync();
            PlayEnvelopeButton.IsEnabled = true;
        }
    }

    private async Task ChangeVolumeAsync(double from, double to, double durationSeconds, CancellationToken token)
    {
        const int updatesPerSecond = 40;
        int steps = Math.Max(1, (int)(durationSeconds * updatesPerSecond));
        TimeSpan interval = TimeSpan.FromSeconds(durationSeconds / steps);
        for (int step = 1; step <= steps; step++)
        {
            token.ThrowIfCancellationRequested();
            double volume = from + ((to - from) * step / steps);
            _synth.Configure(new SynthSettings(Waveform.Sine, 440, volume));
            await Task.Delay(interval, token);
        }
    }

    protected override void OnDisappearing()
    {
        _playbackCancellation?.Cancel();
        base.OnDisappearing();
    }

    private async void OnCatalogClicked(object? sender, EventArgs e) => await Navigation.PushAsync(_catalogPage);
}
