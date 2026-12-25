using System;
using System.IO;
using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

public sealed class GorgeMusicTests
{
    public static TheoryData<int> Layers() { var d = new TheoryData<int>(); for (var i = 0; i < GorgeMusic.Count; i++) d.Add(i); return d; }

    [Theory, MemberData(nameof(Layers))]
    public void A_layer_is_loud_clean_and_closes_on_itself(int layer)
    {
        var d = GorgeMusic.Make(layer); Assert.Equal(GorgeMusic.Length, d.Length); Assert.All(d, v => Assert.True(MathF.Abs(v) <= .921f)); Assert.True(d.Average(v => v * v) > .0004, "too quiet"); Assert.True(MathF.Abs(d.Average()) < .05f, "leans to one side"); var most = 0f; for (var i = 1; i < d.Length; i++) most = MathF.Max(most, MathF.Abs(d[i] - d[i - 1])); Assert.True(MathF.Abs(d[0] - d[^1]) <= most, $"clicks where it starts again, {d[^1]} to {d[0]}, elsewhere at most {most}");
    }

    [Fact]
    public void The_kick_comes_a_hundred_and_eighty_times_a_minute()
    {
        var d = GorgeMusic.Make(GorgeMusic.Kick); for (var b = 0; b < 28; b++) { double Power(int from) { var s = 0.0; for (var i = 0; i < 1500; i++) s += d[from + i] * d[from + i]; return s; } Assert.True(Power(b * GorgeMusic.Beat) > 1.5 * Power(b * GorgeMusic.Beat + GorgeMusic.Beat - 1600), "beat " + b); }
    }

    [Fact]
    public void The_party_changes_and_falls_silent_down_to_the_heart()
    {
        var l = new float[GorgeMusic.Count]; var seen = new System.Collections.Generic.HashSet<string>(); var alone = 0; for (var bar = 0; bar < 8 * 48; bar++) { GorgeMusic.Levels(bar, l); Assert.All(l, v => Assert.InRange(v, 0f, 1f)); seen.Add(string.Join(",", l)); if (l[GorgeMusic.Heart] == 1f && l[GorgeMusic.Kick] == 0f && l[GorgeMusic.Broken] == 0f) alone++; } Assert.True(seen.Count >= 8); Assert.True(alone > 20);
    }

    /// <summary>Writes a minute and a half of it for ears: GORGE_MUSIC=file.wav dotnet test --filter Writes_it_down</summary>
    [Fact]
    public void Writes_it_down()
    {
        var file = Environment.GetEnvironmentVariable("GORGE_MUSIC"); if (string.IsNullOrEmpty(file)) return; var all = Enumerable.Range(0, GorgeMusic.Count).AsParallel().AsOrdered().Select(GorgeMusic.Make).ToArray(); var mix = new[] { .80f, .72f, .42f, .26f, .34f, .20f, .30f, .70f }; const int bars = 72; using var w = new BinaryWriter(File.Create(file)); var n = bars * GorgeMusic.Bar; w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(GorgeMusic.Rate); w.Write(GorgeMusic.Rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(n * 2);
        var now = new float[GorgeMusic.Count]; var to = new float[GorgeMusic.Count]; for (var i = 0; i < n; i++) { if (i % GorgeMusic.Bar == 0) GorgeMusic.Levels(i / GorgeMusic.Bar, to); var s = 0f; for (var k = 0; k < now.Length; k++) { now[k] += (to[k] - now[k]) * .002f; s += all[k][i % GorgeMusic.Length] * now[k] * mix[k]; } w.Write((short)(MathF.Tanh(s * 1.1f) * 31000f)); }
    }
}
