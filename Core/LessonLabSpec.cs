namespace SynthLearningApp.Core;

public sealed record LabParameter(string Name, double Minimum, double Maximum, double Initial, string Unit);

public sealed record LessonLabSpec(
    LabParameter A,
    LabParameter B,
    Func<double, double, string> Describe);

public static class LessonLabs
{
    public static LessonLabSpec For(int lesson) => lesson switch
    {
        3 => new(new("Cutoff", 100, 10000, 1800, "Hz"), new("Resonance", 0, 1, .25, "%"),
            (a, b) => $"{a:0} Hzより上の倍音を弱め、境界付近を{b:P0}強調します。"),
        4 => new(new("VCA Level", 0, 1, .7, "%"), new("CV", 0, 1, .8, "%"),
            (a, b) => $"VCA出力 = Level {a:P0} × CV {b:P0} = {a * b:P0}"),
        5 => new(new("LFO Rate", .1, 12, 3, "Hz"), new("Depth", 0, 1, .35, "%"),
            (a, b) => $"1秒間に{a:0.0}回、深さ{b:P0}で音程を揺らします。"),
        6 => new(new("Pitch CV", 0, 5, 2, "V"), new("Gate", 0, 1, 1, "%"),
            (a, b) => $"Pitch CV {a:0.00} V → 約{55 * Math.Pow(2, a):0} Hz / Gate {(b >= .5 ? "ON" : "OFF")}"),
        7 => new(new("VCO 1", 0, 1, .6, "%"), new("VCO 2", 0, 1, .4, "%"),
            (a, b) => $"ミックス比 VCO 1 = {a:P0}、VCO 2 = {b:P0}。合計は{a + b:P0}です。"),
        8 => new(new("Detune", -30, 30, 7, "cent"), new("Unison Voices", 1, 8, 3, "voices"),
            (a, b) => $"中心音から{a:+0.0;-0.0;0} centずらした音を{b:0}声重ねる設定です。"),
        9 => new(new("Noise Color", 0, 1, .25, "%"), new("Cutoff", 200, 12000, 5000, "Hz"),
            (a, b) => $"色{a:P0}のノイズを{b:0} Hzでフィルター処理する設定です。"),
        10 => new(new("Clock Rate", .5, 12, 4, "Hz"), new("Random Range", 0, 24, 12, "semitones"),
            (a, b) => $"毎秒{a:0.0}回、最大±{b:0}半音のランダム値を保持します。"),
        11 => new(new("Modulator", 20, 1000, 220, "Hz"), new("Mod Index", 0, 10, 2, "index"),
            (a, b) => $"{a:0} Hzの変調波をIndex {b:0.0}でCarrierへ加えます。"),
        12 => new(new("Tempo", 40, 240, 120, "BPM"), new("Divider", 1, 16, 4, "÷"),
            (a, b) => $"{a:0} BPMのClockを÷{b:0}し、{60 / a * b:0.00}秒周期を作ります。"),
        13 => new(new("Steps", 2, 16, 8, "steps"), new("Gate Length", .05, .95, .5, "%"),
            (a, b) => $"{a:0}ステップを、各Stepの{b:P0}だけGate ONにして演奏します。"),
        14 => new(new("Delay Time", .05, .8, .3, "sec"), new("Feedback", 0, .9, .45, "%"),
            (a, b) => $"{a:0.00}秒後に、音量{b:P0}で繰り返します。"),
        15 => new(new("Filter", 100, 8000, 1200, "Hz"), new("Envelope Amount", -1, 1, .5, "%"),
            (a, b) => $"ベースパッチ：Filter {a:0} Hz、Envelope Amount {b:+0%;-0%;0%}。"),
        16 => new(new("Tempo", 50, 180, 100, "BPM"), new("Complexity", 1, 10, 5, "level"),
            (a, b) => $"{a:0} BPM、複雑さLevel {b:0}のオリジナルパッチです。"),
        _ => new(new("Parameter A", 0, 1, .5, "%"), new("Parameter B", 0, 1, .5, "%"),
            (a, b) => $"A {a:0.00} / B {b:0.00}")
    };
}
