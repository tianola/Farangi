using System;
using StorybookFarm.Gorge;
using StorybookFarm.Native;
using Xunit;

/// <summary>The Rust music next to the C# one. Without the built library only the way back to C# is tested.</summary>
[Collection("Native")]
public class NativeMusicTests
{
    public static TheoryData<int> Layers() { var d = new TheoryData<int>(); for (var i = 0; i < GorgeMusic.Count; i++) d.Add(i); return d; }

    [Theory, MemberData(nameof(Layers))]
    public void Both_write_the_same_layer(int layer)
    {
        var a = GorgeMusic.Make(layer); var b = NativeMusic.Make(layer); Assert.Equal(a.Length, b.Length); double off = 0, all = 0;
        for (var i = 0; i < a.Length; i++) { off += ((double)a[i] - b[i]) * ((double)a[i] - b[i]); all += (double)a[i] * a[i]; }
        Assert.True(Math.Sqrt(off / all) < .001, $"layer {layer} is {Math.Sqrt(off / all)} away");
    }

    [Fact]
    public void A_layer_that_does_not_exist_is_refused() { Assert.False(NativeMusic.TryMake(99, out _)); Assert.False(NativeMusic.TryMake(-1, out _)); }

    [Fact]
    public void A_build_that_asks_for_the_library_has_it() { if (Environment.GetEnvironmentVariable("FARANGI_NATIVE") == "1") Assert.True(NativeCore.Ready, NativeCore.Why); }
}

/// <summary>These use every core for a while, so they run alone and leave the clocks of the server tests in peace.</summary>
[CollectionDefinition("Native", DisableParallelization = true)]
public class NativeTests { }
