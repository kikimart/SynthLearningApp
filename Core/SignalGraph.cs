namespace SynthLearningApp.Core;
public sealed record SynthModule(string Id, string Name, string LearningGoal);
public sealed record ModuleConnection(string FromId, string ToId);
public static class StarterSignalGraph
{
    public static IReadOnlyList<SynthModule> Modules { get; } = [
        new("vco", "VCO", "波形と周波数で音を作る"), new("volume", "VOLUME", "振幅で音量が変わることを知る"), new("output", "OUTPUT", "信号を再生装置へ送る")];
    public static IReadOnlyList<ModuleConnection> Connections { get; } = [new("vco", "volume"), new("volume", "output")];
}
