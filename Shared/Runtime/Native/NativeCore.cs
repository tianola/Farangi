using System;
using System.Runtime.InteropServices;

namespace StorybookFarm.Native
{
    /// <summary>
    /// The door to farangi_core, the library written in Rust (Native/). Whoever uses it asks Ready first and has a way in C# for the
    /// answer no: a missing file, another version or an unknown processor never stops the game.
    /// </summary>
    public static class NativeCore
    {
        /// <summary>Has to be the ABI of Native/crates/gorge_ffi/src/lib.rs.</summary>
        public const uint Abi = 2;
        public const int Ok = 0;
#if UNITY_IOS && !UNITY_EDITOR
        internal const string Library = "__Internal";
#else
        internal const string Library = "farangi_core";
#endif

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern uint fg_abi();

        /// <summary>Turns the library off for the whole run: FARANGI_NATIVE=0. For comparing, and for a player whose computer has trouble with it.</summary>
        public static readonly bool Off = Environment.GetEnvironmentVariable("FARANGI_NATIVE") == "0";
        /// <summary>Why it is not used, or null.</summary>
        public static string Why { get; private set; }
        public static bool Ready { get; } = Look();

        private static bool Look()
        {
            if (Off) { Why = "turned off"; return false; }
            try { var abi = fg_abi(); if (abi == Abi) return true; Why = "version " + abi + ", wanted " + Abi; }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException) { Why = e.GetType().Name; }
            return false;
        }
    }
}
