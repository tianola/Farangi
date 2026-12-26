using System;
using System.Diagnostics;
using System.Threading;
using StorybookFarm.Native;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Lets a SoundDesk out through the sound card. Unity asks for the next piece on its sound thread, so nothing in there makes an object or
    /// calls into the game. It also keeps count of how long each piece took, because a late one is heard as a gap.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class DeskVoice : MonoBehaviour
    {
        public struct Count { public long Blocks, Late, Jumps; public int Frames; public double Mean, Worst, Limit, Wait; public float Loudest; }

        private volatile SoundDesk _desk; private float[] _pair = new float[0]; private int _rate;
        private long _at, _seek = -1, _blocks, _late, _jumps, _spent, _worst, _wait, _before; private int _frames; private float _loudest;

        /// <summary>Where the music is, in frames of the sound card.</summary>
        public long At => Interlocked.Read(ref _at);
        public void Seek(long frame) => Interlocked.Exchange(ref _seek, frame);

        /// <summary>From here on this desk is heard, or nothing. The caller keeps the desk and gives it back.</summary>
        public void Play(SoundDesk desk, int rate)
        {
            _desk = null; _rate = rate; if (desk == null) { GetComponent<AudioSource>().Stop(); return; }
            // An empty clip keeps the source awake; the desk writes over it.
            var s = GetComponent<AudioSource>(); if (s.clip == null) { s.clip = AudioClip.Create("nothing", rate, 1, rate, false); s.clip.SetData(new float[rate], 0); }
            s.loop = true; s.volume = 1f; s.spatialBlend = 0f; s.priority = 0; s.dopplerLevel = 0f; Interlocked.Exchange(ref _before, 0); _desk = desk; s.Play();
        }

        public Count Counted()
        {
            var ms = 1000.0 / Stopwatch.Frequency; var n = Interlocked.Read(ref _blocks);
            return new Count { Blocks = n, Late = Interlocked.Read(ref _late), Jumps = Interlocked.Read(ref _jumps), Frames = _frames, Mean = n == 0 ? 0 : Interlocked.Read(ref _spent) * ms / n, Worst = Interlocked.Read(ref _worst) * ms, Wait = Interlocked.Read(ref _wait) * ms, Limit = _rate == 0 ? 0 : _frames * 1000.0 / _rate, Loudest = _loudest };
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            var desk = _desk; if (desk == null || channels < 1) return; var began = Stopwatch.GetTimestamp(); var frames = data.Length / channels;
            var seek = Interlocked.Exchange(ref _seek, -1); if (seek >= 0) { Interlocked.Exchange(ref _at, seek); Interlocked.Increment(ref _jumps); } var at = Interlocked.Read(ref _at);
            var into = data; if (channels != 2) { if (_pair.Length != frames * 2) _pair = new float[frames * 2]; into = _pair; } // only when the sound card has another number of speakers, and once
            desk.Render(at, into);
            if (channels == 1) for (var i = 0; i < frames; i++) data[i] = (into[i * 2] + into[i * 2 + 1]) * .5f;
            else if (channels > 2) for (var i = 0; i < frames; i++) { var o = i * channels; data[o] = into[i * 2]; data[o + 1] = into[i * 2 + 1]; for (var c = 2; c < channels; c++) data[o + c] = 0f; }
            Interlocked.Exchange(ref _at, at + frames);

            var top = _loudest; for (var i = 0; i < data.Length; i++) { var v = data[i] < 0f ? -data[i] : data[i]; if (v > top) top = v; } _loudest = top;
            var took = Stopwatch.GetTimestamp() - began; _frames = frames; Interlocked.Increment(ref _blocks); Interlocked.Add(ref _spent, took); if (took > Interlocked.Read(ref _worst)) Interlocked.Exchange(ref _worst, took);
            if (took * (double)_rate > frames * (double)Stopwatch.Frequency) Interlocked.Increment(ref _late);
            var before = Interlocked.Exchange(ref _before, began); if (before != 0 && began - before > Interlocked.Read(ref _wait)) Interlocked.Exchange(ref _wait, began - before);
        }
    }
}
