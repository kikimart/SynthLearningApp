using SynthLearningApp.Audio; using SynthLearningApp.Core;
namespace SynthLearningApp;
public partial class MainPage : ContentPage
{
    private readonly ISynthEngine _synth; private readonly Lesson2Page _lesson2Page; private readonly LessonCatalogPage _catalogPage; private readonly SynthStudioPage _studioPage; private bool _playing;
    public MainPage(ISynthEngine synth, Lesson2Page lesson2Page, LessonCatalogPage catalogPage, SynthStudioPage studioPage) { _synth = synth; _lesson2Page = lesson2Page; _catalogPage = catalogPage; _studioPage = studioPage; InitializeComponent(); _synth.Configure(Settings()); }
    private SynthSettings Settings() => new((Waveform)Math.Max(0, WaveformPicker.SelectedIndex), FrequencySlider.Value, VolumeSlider.Value);
    private void OnWaveformChanged(object? s, EventArgs e) => UpdateEngine();
    private void OnFrequencyChanged(object? s, ValueChangedEventArgs e) { FrequencyValueLabel.Text = $"{e.NewValue:0} Hz"; UpdateEngine(); }
    private void OnVolumeChanged(object? s, ValueChangedEventArgs e) { VolumeValueLabel.Text = $"{e.NewValue:P0}"; UpdateEngine(); }
    private void UpdateEngine() { if (WaveformPicker is not null && FrequencySlider is not null && VolumeSlider is not null) _synth.Configure(Settings()); }
    private async void OnPlayClicked(object? s, EventArgs e)
    {
        PlayButton.IsEnabled = false;
        try
        {
            if (_playing) { await _synth.StopAsync(); _playing = false; PlayButton.Text = "▶ 音を鳴らす"; StatusLabel.Text = "停止中：設定を変えてもう一度聴こう"; }
            else { _synth.Configure(Settings()); await _synth.StartAsync(); _playing = true; PlayButton.Text = "■ 音を止める"; StatusLabel.Text = $"再生中：{FrequencySlider.Value:0} Hz"; }
        }
        catch (Exception ex) { await DisplayAlert("再生できませんでした", ex.Message, "OK"); }
        finally { PlayButton.IsEnabled = true; }
    }
    protected override void OnDisappearing() { _ = _synth.StopAsync(); _playing = false; base.OnDisappearing(); }
    private async void OnLesson2Clicked(object? sender, EventArgs e)
    {
        await _synth.StopAsync();
        _playing = false;
        PlayButton.Text = "▶ 音を鳴らす";
        await Navigation.PushAsync(_lesson2Page);
    }
    private async void OnCatalogClicked(object? sender, EventArgs e) => await Navigation.PushAsync(_catalogPage);
    private async void OnStudioClicked(object? sender, EventArgs e) => await Navigation.PushAsync(_studioPage);
}
