using System;
using System.Threading;
using System.Threading.Tasks;
using StorybookFarm.Native;
using Xunit;

/// <summary>The desk in Rust next to the one in C#. Without the built library both sides are the C# one.</summary>
[Collection("Native")]
public class SoundDeskTests
{
    private static float[] Noise(int seed, int n) { var r = new Random(seed); var d = new float[n]; for (var i = 0; i < n; i++) d[i] = (float)r.NextDouble() - .5f; return d; }

    [Theory, InlineData(44100), InlineData(48000)]
    public void Both_sound_the_same_under_busy_hands(int rate)
    {
        using var a = new SoundDesk(rate); using var b = new SoundDesk(rate, native: false); Assert.False(b.Native); var r = new Random(3); double off = 0, all = 0;
        for (var i = 0; i < 8; i++) { var d = Noise(i, 7001 + i); Assert.True(a.Load(i, d)); Assert.True(b.Load(i, d)); }
        float[] x = new float[1024], y = new float[1024];
        for (var block = 0; block < 400; block++)
        {
            if (block % 5 == 0) { var k = new DeskKnobs { Tone = (float)r.NextDouble() * 2 - 1, Delay = (float)r.NextDouble() * .02f, Left = (float)r.NextDouble() * 60, Right = (float)r.NextDouble() * 60 }; for (var f = 0; f < 8; f++) k[f] = (float)r.NextDouble(); Assert.True(a.Turn(k)); Assert.True(b.Turn(k)); }
            Assert.True(a.Render(block * 512L - 5000, x)); Assert.True(b.Render(block * 512L - 5000, y)); for (var i = 0; i < x.Length; i++) { off += Math.Pow(x[i] - y[i], 2); all += y[i] * y[i]; }
        }
        Assert.True(all > 1); Assert.True(Math.Sqrt(off / all) < 1e-5, Math.Sqrt(off / all).ToString());
    }

    [Theory, InlineData(true), InlineData(false)]
    public void Refuses_what_it_cannot_use(bool native)
    {
        using var desk = new SoundDesk(48000, native); Assert.False(desk.Load(8, new float[4])); Assert.False(desk.Load(-1, new float[4])); Assert.False(desk.Load(0, new[] { float.NaN })); Assert.False(desk.Turn(new DeskKnobs { Tone = float.NaN })); Assert.True(desk.Load(0, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundDesk(1, native));
    }

    [Theory, InlineData(true), InlineData(false)]
    public async Task May_be_closed_while_it_sounds(bool native)
    {
        for (var round = 0; round < 20; round++)
        {
            var desk = new SoundDesk(48000, native); desk.Load(0, Noise(1, 5000)); desk.Turn(new DeskKnobs { Fader0 = 1 }); using var on = new ManualResetEventSlim();
            var sound = Task.Run(() => { var d = new float[2048]; try { for (var i = 0; i < 300; i++) { desk.Render(i * 1024L, d); on.Set(); } } catch (ObjectDisposedException) { } });
            on.Wait(); desk.Dispose(); await sound;
        }
    }
}
