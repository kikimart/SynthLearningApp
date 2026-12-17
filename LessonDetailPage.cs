using SynthLearningApp.Core;
using SynthLearningApp.Audio;

namespace SynthLearningApp;

public sealed class LessonDetailPage : ContentPage
{
    private readonly LessonDefinition _lesson;
    private readonly ISynthEngine _synth;
    private CancellationTokenSource? _previewCancellation;

    public LessonDetailPage(LessonDefinition lesson, ISynthEngine synth)
    {
        _lesson = lesson;
        _synth = synth;
        Title = $"Lesson {lesson.Number}";
        BackgroundColor = Color.FromArgb("#10141D");
        Content = BuildContent();
    }

    private View BuildContent()
    {
        var stack = new VerticalStackLayout { Padding = 20, Spacing = 16 };
        stack.Add(MakeLabel($"LESSON {_lesson.Number:00}", 12, true, _lesson.AccentColor));
        stack.Add(MakeLabel(_lesson.Title, 25, true));
        stack.Add(MakeLabel(_lesson.Subtitle, 15, false, "#B8C2D1"));
        stack.Add(MakeCard("今日の学習目標", _lesson.Goal, _lesson.AccentColor));
        stack.Add(MakeCard("信号経路", _lesson.SignalPath, "#6EA8FE", 18));
        if (_lesson.Number >= 3) stack.Add(BuildInteractiveLab());
        stack.Add(MakeListCard("重要ポイント", _lesson.KeyPoints, "#F4B860"));
        stack.Add(MakeCard("やってみよう", _lesson.Experiment, "#60D6B4"));
        stack.Add(MakeListCard("確認できたかな？", _lesson.Checklist.Select(x => $"□ {x}"), "#C4A7E7"));

        var navigation = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 10 };
        var previous = new Button { Text = "← 前のLesson", BackgroundColor = Color.FromArgb("#253044"), TextColor = Colors.White, CornerRadius = 12, IsEnabled = _lesson.Number > 1 };
        var next = new Button { Text = _lesson.Number == LessonCatalog.All.Count ? "一覧へ" : "次のLesson →", BackgroundColor = Color.FromArgb(_lesson.AccentColor), TextColor = Color.FromArgb("#081426"), CornerRadius = 12 };
        previous.Clicked += async (_, _) => await OpenLessonAsync(_lesson.Number - 1);
        next.Clicked += async (_, _) =>
        {
            if (_lesson.Number == LessonCatalog.All.Count) await Navigation.PopAsync();
            else await OpenLessonAsync(_lesson.Number + 1);
        };
        navigation.Add(previous);
        navigation.Add(next, 1);
        stack.Add(navigation);
        return new ScrollView { Content = stack };
    }

    private async Task OpenLessonAsync(int number)
    {
        LessonDefinition lesson = LessonCatalog.All[number - 1];
        await Navigation.PushAsync(new LessonDetailPage(lesson, _synth));
    }

    private View BuildInteractiveLab()
    {
        LessonLabSpec spec = LessonLabs.For(_lesson.Number);
        var panel = new VerticalStackLayout { Spacing = 9 };
        panel.Add(MakeLabel("操作して確かめよう", 18, true, _lesson.AccentColor));

        var aValue = MakeLabel(Format(spec.A, spec.A.Initial), 13, true, _lesson.AccentColor);
        var aHeader = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
        aHeader.Add(MakeLabel(spec.A.Name, 14, true)); aHeader.Add(aValue, 1);
        var aSlider = new Slider { Minimum = spec.A.Minimum, Maximum = spec.A.Maximum, Value = spec.A.Initial, MinimumTrackColor = Color.FromArgb(_lesson.AccentColor), ThumbColor = Color.FromArgb(_lesson.AccentColor) };
        panel.Add(aHeader); panel.Add(aSlider);

        var bValue = MakeLabel(Format(spec.B, spec.B.Initial), 13, true, "#F4B860");
        var bHeader = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)] };
        bHeader.Add(MakeLabel(spec.B.Name, 14, true)); bHeader.Add(bValue, 1);
        var bSlider = new Slider { Minimum = spec.B.Minimum, Maximum = spec.B.Maximum, Value = spec.B.Initial, MinimumTrackColor = Color.FromArgb("#F4B860"), ThumbColor = Color.FromArgb("#F4B860") };
        panel.Add(bHeader); panel.Add(bSlider);

        var monitor = MakeLabel(spec.Describe(aSlider.Value, bSlider.Value), 13, false, "#D5DEEA");
        var signal = MakeLabel(SignalMeter(aSlider.Value, spec.A.Minimum, spec.A.Maximum), 17, true, "#60D6B4");
        panel.Add(monitor); panel.Add(signal);

        void Update()
        {
            aValue.Text = Format(spec.A, aSlider.Value);
            bValue.Text = Format(spec.B, bSlider.Value);
            monitor.Text = spec.Describe(aSlider.Value, bSlider.Value);
            signal.Text = SignalMeter(aSlider.Value, spec.A.Minimum, spec.A.Maximum);
        }
        aSlider.ValueChanged += (_, _) => Update();
        bSlider.ValueChanged += (_, _) => Update();

        var preview = new Button { Text = "▶ 変化を聴く", BackgroundColor = Color.FromArgb(_lesson.AccentColor), TextColor = Color.FromArgb("#081426"), FontAttributes = FontAttributes.Bold, CornerRadius = 12, HeightRequest = 50 };
        preview.Clicked += async (_, _) =>
        {
            preview.IsEnabled = false;
            _previewCancellation?.Cancel();
            _previewCancellation?.Dispose();
            _previewCancellation = new CancellationTokenSource();
            try { await PlayPreviewAsync(aSlider.Value, bSlider.Value, _previewCancellation.Token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { await DisplayAlert("再生できませんでした", ex.Message, "OK"); }
            finally { await _synth.StopAsync(); preview.IsEnabled = true; }
        };
        panel.Add(preview);

        return new Border { BackgroundColor = Color.FromArgb("#172235"), Stroke = Color.FromArgb(_lesson.AccentColor), Padding = 16, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 }, Content = panel };
    }

    private async Task PlayPreviewAsync(double a, double b, CancellationToken token)
    {
        switch (_lesson.Number)
        {
            case 3:
                await PlayToneAsync(Waveform.Sawtooth, Math.Clamp(a / 4, 110, 880), .35 + b * .25, 1.8, token);
                break;
            case 4:
                await PlayToneAsync(Waveform.Sine, 440, a * b * .6, 1.5, token);
                break;
            case 5:
                await StartToneAsync(Waveform.Sine, 440, .3);
                for (int i = 0; i < 120; i++)
                {
                    token.ThrowIfCancellationRequested();
                    double frequency = 440 * Math.Pow(2, Math.Sin(i * a * Math.PI / 20) * b / 12);
                    _synth.Configure(new SynthSettings(Waveform.Sine, frequency, .3));
                    await Task.Delay(25, token);
                }
                break;
            case 6:
                if (b < .5) return;
                await PlayToneAsync(Waveform.Square, 55 * Math.Pow(2, a), .25, 1.4, token);
                break;
            case 7:
                await PlayToneAsync(Waveform.Sawtooth, 220, Math.Min(.6, (a + b) * .35), 1.5, token);
                break;
            case 8:
                double detuned = 440 * Math.Pow(2, a / 1200);
                for (int i = 0; i < Math.Clamp((int)b, 1, 8); i++)
                    await PlayToneAsync(Waveform.Sawtooth, i % 2 == 0 ? 440 : detuned, .24, .28, token);
                break;
            case 9:
                Random random = Random.Shared;
                await StartToneAsync(Waveform.Square, 1000, .18);
                for (int i = 0; i < 80; i++)
                {
                    token.ThrowIfCancellationRequested();
                    _synth.Configure(new SynthSettings(Waveform.Square, 80 + random.NextDouble() * Math.Min(a * 12000 + 300, b), .12 + random.NextDouble() * .12));
                    await Task.Delay(20, token);
                }
                break;
            case 10:
                for (int i = 0; i < 10; i++)
                {
                    double semitone = (Random.Shared.NextDouble() * 2 - 1) * b;
                    await PlayToneAsync(Waveform.Square, 330 * Math.Pow(2, semitone / 12), .22, Math.Max(.06, .45 / a), token);
                }
                break;
            case 11:
                await StartToneAsync(Waveform.Sine, 220, .25);
                for (int i = 0; i < 100; i++)
                {
                    token.ThrowIfCancellationRequested();
                    double f = 220 + Math.Sin(i * a * .0008) * Math.Min(600, a * b * .1);
                    _synth.Configure(new SynthSettings(Waveform.Sine, Math.Max(30, f), .25));
                    await Task.Delay(20, token);
                }
                break;
            case 12:
                for (int i = 0; i < 8; i++) await PlayToneAsync(Waveform.Square, i % Math.Max(1, (int)b) == 0 ? 660 : 330, .2, 30 / a, token);
                break;
            case 13:
                int[] notes = [0, 3, 7, 10, 7, 3, 12, 10, 5, 8, 12, 15, 12, 8, 5, 3];
                for (int i = 0; i < (int)a; i++) await PlayToneAsync(Waveform.Sawtooth, 220 * Math.Pow(2, notes[i] / 12d), .23, .12 + b * .25, token);
                break;
            case 14:
                double level = .45;
                for (int i = 0; i < 6 && level > .02; i++) { await PlayToneAsync(Waveform.Sine, 440, level, .12, token); await Task.Delay(TimeSpan.FromSeconds(a), token); level *= b; }
                break;
            case 15:
                await PlayToneAsync(Waveform.Sawtooth, Math.Clamp(a / 5, 80, 440), .25 + Math.Abs(b) * .15, 1.8, token);
                break;
            case 16:
                int count = Math.Clamp((int)b, 1, 10);
                for (int i = 0; i < count; i++) await PlayToneAsync((Waveform)(i % 4), 220 * Math.Pow(2, (i * 3 % 12) / 12d), .22, 30 / a, token);
                break;
        }
    }

    private async Task StartToneAsync(Waveform waveform, double frequency, double volume)
    {
        _synth.Configure(new SynthSettings(waveform, frequency, Math.Clamp(volume, 0, 1)));
        await _synth.StartAsync();
    }

    private async Task PlayToneAsync(Waveform waveform, double frequency, double volume, double seconds, CancellationToken token)
    {
        await StartToneAsync(waveform, frequency, volume);
        await Task.Delay(TimeSpan.FromSeconds(seconds), token);
        await _synth.StopAsync();
    }

    private static string Format(LabParameter parameter, double value) => parameter.Unit switch
    {
        "%" => value.ToString("P0"),
        "Hz" => $"{value:0.0} Hz",
        "BPM" => $"{value:0} BPM",
        "sec" => $"{value:0.00} 秒",
        "V" => $"{value:0.00} V",
        "cent" => $"{value:+0.0;-0.0;0} cent",
        "voices" => $"{value:0} voices",
        "steps" => $"{value:0} steps",
        "÷" => $"÷{value:0}",
        "index" => $"{value:0.0}",
        "level" => $"Level {value:0}",
        _ => $"{value:0.00}"
    };

    private static string SignalMeter(double value, double minimum, double maximum)
    {
        int active = (int)Math.Round((value - minimum) / (maximum - minimum) * 12);
        return $"SIGNAL  {new string('■', active)}{new string('□', 12 - active)}";
    }

    protected override void OnDisappearing()
    {
        _previewCancellation?.Cancel();
        _ = _synth.StopAsync();
        base.OnDisappearing();
    }

    private static Border MakeCard(string heading, string body, string accent, double bodySize = 14)
    {
        var content = new VerticalStackLayout { Spacing = 7 };
        content.Add(MakeLabel(heading, 17, true, accent));
        content.Add(MakeLabel(body, bodySize));
        return new Border { BackgroundColor = Color.FromArgb("#1A2230"), Stroke = Color.FromArgb("#334155"), Padding = 16, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 }, Content = content };
    }

    private static Border MakeListCard(string heading, IEnumerable<string> items, string accent)
    {
        var content = new VerticalStackLayout { Spacing = 7 };
        content.Add(MakeLabel(heading, 17, true, accent));
        foreach (string item in items) content.Add(MakeLabel($"• {item}", 14));
        return new Border { BackgroundColor = Color.FromArgb("#1A2230"), Stroke = Color.FromArgb("#334155"), Padding = 16, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 }, Content = content };
    }

    private static Label MakeLabel(string text, double size, bool bold = false, string color = "#F4F7FB") => new()
    {
        Text = text,
        FontSize = size,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        TextColor = Color.FromArgb(color)
    };
}
