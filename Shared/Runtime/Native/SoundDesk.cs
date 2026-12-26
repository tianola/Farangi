using System;
using System.Runtime.InteropServices;

namespace StorybookFarm.Native
{
    /// <summary>What the hands and the feet decide. The same layout as Knobs in Native/crates/gorge_core/src/desk.rs.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DeskKnobs
    {
        public float Fader0, Fader1, Fader2, Fader3, Fader4, Fader5, Fader6, Fader7;
        /// <summary>-1 leaves only the low, 0 leaves everything, 1 leaves only the high.</summary>
        public float Tone;
        /// <summary>How many seconds the right wall of speakers comes after the left one.</summary>
        public float Delay;
        /// <summary>Metres from the listener to each wall. Only their difference is heard.</summary>
        public float Left, Right;

        /// <summary>The faders by number, 0 to 7.</summary>
        public float this[int i]
        {
            get => i switch { 0 => Fader0, 1 => Fader1, 2 => Fader2, 3 => Fader3, 4 => Fader4, 5 => Fader5, 6 => Fader6, 7 => Fader7, _ => throw new ArgumentOutOfRangeException(nameof(i)) };
            set { switch (i) { case 0: Fader0 = value; break; case 1: Fader1 = value; break; case 2: Fader2 = value; break; case 3: Fader3 = value; break; case 4: Fader4 = value; break; case 5: Fader5 = value; break; case 6: Fader6 = value; break; case 7: Fader7 = value; break; default: throw new ArgumentOutOfRangeException(nameof(i)); } }
        }
    }

    /// <summary>
    /// The sound desk of the freetekno hall. Load loops, Turn the knobs from the game, Render from the sound thread
    /// (OnAudioFilterRead). Works in Rust when the library is there and in C# when it is not.
    /// </summary>
    public sealed class SoundDesk : IDisposable
    {
        public const int Loops = 8;
        private readonly Handle _rust; private readonly PlainDesk _plain;
        public bool Native => _rust != null;

        /// <param name="rate">Frames a second of the sound card: AudioSettings.outputSampleRate.</param>
        public SoundDesk(int rate, bool native = true)
        {
            if (rate < 8000 || rate > 192000) throw new ArgumentOutOfRangeException(nameof(rate));
            if (native && NativeCore.Ready) { var h = fg_desk_new((uint)rate); if (h.IsInvalid) h.Dispose(); else { _rust = h; return; } }
            _plain = new PlainDesk(rate);
        }

        /// <summary>Copies a loop of 44,100 samples a second under a fader; null takes it away. For a loading moment: Render answers with silence meanwhile.</summary>
        public bool Load(int which, float[] sound)
        {
            sound ??= Array.Empty<float>(); if (which < 0 || which >= Loops) return false;
            return _rust != null ? fg_desk_load(_rust, (uint)which, sound, (uint)sound.Length) == NativeCore.Ok : _plain.Load(which, sound);
        }

        /// <summary>From any thread. The sound glides to the new place. False, and nothing changes, when a value is not a number.</summary>
        public bool Turn(in DeskKnobs to) => _rust != null ? fg_desk_turn(_rust, in to) == NativeCore.Ok : _plain.Turn(to);

        /// <summary>Fills a buffer of left, right, left, right. The clock counts frames of the sound card: the same clock gives everyone the same music.</summary>
        public bool Render(long at, float[] stereo)
        {
            if (_rust == null) return _plain.Render(at, stereo);
            // One frame less when the buffer is odd; the sound card never asks for that.
            if (fg_desk_render(_rust, at, stereo, (uint)stereo.Length / 2) == NativeCore.Ok) return true; Array.Clear(stereo, 0, stereo.Length); return false;
        }

        public void Dispose() => _rust?.Dispose();

        /// <summary>The runtime counts who is inside a call, so the desk is given back only after the sound thread has left it.</summary>
        private sealed class Handle : SafeHandle
        {
            public Handle() : base(IntPtr.Zero, true) { }
            public override bool IsInvalid => handle == IntPtr.Zero;
            protected override bool ReleaseHandle() { fg_desk_free(handle); return true; }
        }

        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern Handle fg_desk_new(uint rate);
        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern void fg_desk_free(IntPtr desk);
        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern int fg_desk_load(Handle desk, uint which, [In] float[] sound, uint length);
        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern int fg_desk_turn(Handle desk, in DeskKnobs knobs);
        [DllImport(NativeCore.Library, CallingConvention = CallingConvention.Cdecl)] private static extern int fg_desk_render(Handle desk, long at, [Out] float[] into, uint frames);
    }
}
