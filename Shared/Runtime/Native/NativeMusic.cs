using System.Runtime.InteropServices;
using StorybookFarm.Gorge;

namespace StorybookFarm.Native
{
    /// <summary>The layers of GorgeMusic, worked out in Rust when it is there and in C# when it is not. May be called from any thread.</summary>
    public static class NativeMusic
    {
        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern int fg_music_layer(uint layer, [Out] float[] into, uint length);

        public static float[] Make(int layer) => TryMake(layer, out var d) ? d : GorgeMusic.Make(layer);

        public static bool TryMake(int layer, out float[] into)
        {
            into = null; if (layer < 0 || !NativeCore.Ready) return false;
            var d = new float[GorgeMusic.Length]; if (fg_music_layer((uint)layer, d, (uint)d.Length) != NativeCore.Ok) return false; into = d; return true;
        }
    }
}
