using System;
using System.Threading;

namespace StorybookFarm.Native
{
    /// <summary>desk.rs in C#, for where the library is missing. Change the two together: Tests/Native holds them next to each other.</summary>
    internal sealed class PlainDesk
    {
        private const double Furthest = .25, Sound = 343, Split = 120; private const int Loops = SoundDesk.Loops;
        private readonly double _rate; private readonly object _inside = new object(); private readonly float[][] _loops = new float[Loops][]; private readonly double[] _faders = new double[Loops], _past; private int _head;
        private double _tone, _pitch, _late, _band, _hum, _la, _lb, _lc, _ra, _rb, _rc; private volatile float[] _knobs = new float[Loops + 4];

        public PlainDesk(int rate) { _rate = rate; var room = 1; while (room < (int)(Furthest * rate) + 4) room *= 2; _past = new double[room]; }

        public bool Load(int which, float[] sound)
        {
            foreach (var v in sound) if (!Number(v)) return false; var mine = (float[])sound.Clone(); lock (_inside) _loops[which] = mine; return true;
        }

        public bool Turn(in DeskKnobs to)
        {
            var k = new float[Loops + 4]; for (var i = 0; i < Loops; i++) k[i] = to[i]; k[Loops] = to.Tone; k[Loops + 1] = to.Delay; k[Loops + 2] = to.Left; k[Loops + 3] = to.Right;
            foreach (var v in k) if (!Number(v)) return false; _knobs = k; return true;
        }

        public bool Render(long at, float[] d)
        {
            if (!Monitor.TryEnter(_inside)) { Array.Clear(d, 0, d.Length); return false; }
            try { Work(at, d); return true; } finally { Monitor.Exit(_inside); }
        }

        private void Work(long at, float[] d)
        {
            var k = _knobs; double quick = Glide(.008), slow = Glide(.06), split = 1 - Math.Exp(-2 * Math.PI * Split / _rate), tone = Clamp(k[Loops], -1, 1);
            var hertz = tone < 0 ? 16000 * Math.Exp(5.586 * tone) : 20 * Math.Exp(5.704 * tone); var pitch = 2 * Math.Sin(Math.PI * Math.Min(hertz / _rate, .16));
            var late = Clamp(k[Loops + 1] + ((double)k[Loops + 3] - k[Loops + 2]) / Sound, -Furthest, Furthest); var step = 44100.0 / _rate; var mask = _past.Length - 1;
            for (var i = 0; i + 1 < d.Length; i += 2)
            {
                double when = (at + i / 2) * step, sum = 0;
                for (var v = 0; v < Loops; v++) { _faders[v] += (Clamp(k[v], 0, 1) - _faders[v]) * quick; var loop = _loops[v]; if (_faders[v] > 1e-5 && loop != null && loop.Length > 0) sum += Read(loop, when) * _faders[v]; }
                _tone += (tone - _tone) * quick; _pitch += (pitch - _pitch) * quick; _hum += _pitch * _band + 1e-18; var high = sum - _hum - .8 * _band; _band += _pitch * high; sum += ((_tone < 0 ? _hum : high) - sum) * Math.Min(Math.Abs(_tone) * 8, 1);
                _head = (_head + 1) & mask; _past[_head] = sum; _late += (late - _late) * slow; double left = Back(Math.Max(-_late, 0) * _rate, mask), right = Back(Math.Max(_late, 0) * _rate, mask);
                Cut(ref _la, ref _lb, ref _lc, ref left, split); Cut(ref _ra, ref _rb, ref _rc, ref right, split); var low = (_lb + _rb) * .5; d[i] = (float)Math.Tanh((low + left * .75 + right * .25) * .8); d[i + 1] = (float)Math.Tanh((low + right * .75 + left * .25) * .8);
            }
        }

        private static bool Number(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static double Clamp(double v, double least, double most) => v < least ? least : v > most ? most : v;
        private double Glide(double seconds) => 1 - Math.Exp(-1 / (seconds * _rate));
        private double Back(double far, int mask) { var whole = (int)far; double a = _past[(_head - whole) & mask], b = _past[(_head - whole - 1) & mask]; return a + (b - a) * (far - whole); }
        private static void Cut(ref double a, ref double b, ref double c, ref double x, double by) { a += (x - a) * by; b += (a - b) * by; var high = x - a; c += (high - c) * by; x = c - high; }
        private static double Read(float[] d, double when)
        {
            var whole = Math.Floor(when); var t = when - whole; var n = d.Length; var i = (int)((long)whole % n); if (i < 0) i += n; if (t == 0) return d[i];
            var i1 = i + 1 == n ? 0 : i + 1; var i2 = i1 + 1 == n ? 0 : i1 + 1; double a = d[i == 0 ? n - 1 : i - 1], b = d[i], c = d[i1], e = d[i2]; double p = a - 2.5 * b + 2 * c - .5 * e, q = .5 * (e - a) + 1.5 * (b - c); return ((q * t + p) * t + .5 * (c - a)) * t + b;
        }
    }
}
