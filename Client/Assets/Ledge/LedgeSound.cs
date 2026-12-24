using System;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    // Every sound of the piece is worked out here when it starts: wind, fire, wood, water, a bell and a radio far away.
    public sealed class LedgeSound
    {
        private const int Rate = 22050;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); private readonly Transform root; private readonly AudioSource ears; private readonly AudioSource[] pool = new AudioSource[10]; private int next;
        public readonly AudioSource Wind, Fire, Coals, Boil, Radio, Phone, Crank, Rope, Town, Kettle;

        public LedgeSound(Transform root, Transform head)
        {
            this.root = root; Compose(); ears = Source("Ears", head, null, 1f, 0f);
            for (var i = 0; i < pool.Length; i++) pool[i] = Source("One " + i, root, null, 14f, 1f);
            Wind = Loop("Wind", head, "wind", .34f, 1f, 0f); Town = Loop("Town", null, "town", .5f, 60f, .8f); Town.transform.position = new Vector3(0f, -4f, 26f);
            Fire = Loop("Fire", null, "fire", 0f, 9f, 1f); Coals = Loop("Coals", null, "fire", 0f, 3f, 1f); Coals.pitch = 1.5f; Boil = Loop("Boil", null, "boil", 0f, 4f, 1f); Radio = Loop("Radio", null, "tune1", 0f, 11f, 1f); Phone = Loop("Phone", null, "ring", 0f, 18f, 1f); Crank = Loop("Crank", null, "crank", 0f, 14f, 1f); Rope = Loop("Rope", null, "rope", 0f, 16f, 1f); Kettle = Loop("Kettle", null, "boil", 0f, 5f, 1f); Kettle.pitch = .6f;
        }

        public AudioClip Clip(string name) => clips[name]; public IEnumerable<AudioClip> All => clips.Values;

        private AudioSource Source(string name, Transform parent, AudioClip clip, float far, float space)
        {
            var s = new GameObject("Sound " + name).AddComponent<AudioSource>(); s.transform.SetParent(parent != null ? parent : root, false); s.clip = clip; s.playOnAwake = false; s.spatialBlend = space; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = .6f; s.maxDistance = far; s.dopplerLevel = 0f; return s;
        }

        private AudioSource Loop(string name, Transform parent, string clip, float volume, float far, float space) { var s = Source(name, parent, clips[clip], far, space); s.loop = true; s.volume = volume; s.Play(); return s; }

        public void At(string name, Vector3 where, float volume = 1f, float pitch = 1f) { var s = pool[next++ % pool.Length]; s.transform.position = where; s.pitch = pitch * UnityEngine.Random.Range(.96f, 1.04f); s.maxDistance = name == "bell" ? 60f : 14f; s.PlayOneShot(clips[name], volume); }
        public void Here(string name, float volume = 1f) => ears.PlayOneShot(clips[name], volume);

        private void Add(string name, float seconds, Action<float[]> fill, bool loop = false, float peak = .8f)
        {
            var data = new float[(int)(seconds * Rate)]; fill(data);
            if (loop) { var n = Mathf.Min(data.Length / 4, Rate / 2); var kept = data.Length - n; for (var i = 0; i < n; i++) { var k = i / (float)n; data[i] = data[i] * Mathf.Sqrt(k) + data[kept + i] * Mathf.Sqrt(1f - k); } Array.Resize(ref data, kept); }
            var top = 1e-4f; foreach (var v in data) top = Mathf.Max(top, Mathf.Abs(v)); for (var i = 0; i < data.Length; i++) data[i] *= peak / top;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false); clip.SetData(data, 0); clips[name] = clip;
        }

        private static System.Random random = new System.Random(5);
        private static float White() => (float)random.NextDouble() * 2f - 1f;

        // Noise through a band that can move while it plays.
        private static void Band(float[] d, Func<float, float> pitch, Func<float, float> loud, float width, float from = 0f, float to = 1e9f)
        {
            float low = 0f, band = 0f; for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; if (t < from || t > to) continue; var f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(.22f, pitch(t) / Rate)); var high = White() - low - width * band; band += f * high; low += f * band; d[i] += band * loud(t); }
        }

        private static void Tick(float[] d, float at, float pitch, float fall, float loud, float noise = 0f)
        {
            var s = (int)(at * Rate); for (var i = 0; i < fall * 6f * Rate && s + i < d.Length; i++) { var t = i / (float)Rate; d[s + i] += (Mathf.Sin(t * pitch * 6.28318f) * (1f - noise) + White() * noise) * Mathf.Exp(-t / fall) * loud; }
        }

        private static void Pluck(float[] d, float at, float pitch, float loud, float damp = .992f, float bright = .5f)
        {
            var n = Mathf.Max(2, Mathf.RoundToInt(Rate / pitch)); var ring = new float[n]; var last = 0f; for (var i = 0; i < n; i++) { last = Mathf.Lerp(last, White(), bright); ring[i] = last; } var s = (int)(at * Rate);
            for (var i = 0; i < Rate * 2.2f && s + i < d.Length; i++) { var k = i % n; var v = ring[k]; ring[k] = (v + ring[(k + 1) % n]) * .5f * damp; if (s + i >= 0) d[s + i] += v * loud; }
        }

        private static float Note(int half) => 146.83f * Mathf.Pow(2f, half / 12f);

        private void Tune(string name, int[] melody, int[] bass, float beat, bool far)
        {
            Add(name, melody.Length * beat + .5f, d =>
            {
                for (var i = 0; i < melody.Length; i++)
                {
                    var at = i * beat + (i % 2 == 1 ? beat * .08f : 0f); if (melody[i] > -90) { Pluck(d, at, Note(melody[i] + 12), .5f, .991f, .75f); Pluck(d, at + .006f, Note(melody[i] + 12) * 1.004f, .4f, .991f, .75f); if (i % 8 == 5) for (var k = 1; k < 4; k++) Pluck(d, at + k * beat * .25f, Note(melody[i] + 12), .3f, .985f, .75f); }
                    if (i % 4 == 0) Pluck(d, at, Note(bass[i / 4 % bass.Length] - 12), .6f, .995f, .25f); else if (i % 4 == 2) foreach (var third in new[] { 0, 3, 7 }) Pluck(d, at, Note(bass[i / 4 % bass.Length] + third), .16f, .985f, .4f);
                }
                float low = 0f, was = 0f; for (var i = 0; i < d.Length; i++) { low += (d[i] - low) * (far ? .30f : .42f); var x = low; d[i] = (float)Math.Tanh((x - was) * 2.6f); was += (x - was) * .07f; d[i] += White() * .012f + (random.NextDouble() < .0005 ? White() * .35f : 0f); }
            }, true, .6f);
        }

        private void Compose()
        {
            random = new System.Random(5);
            Add("wind", 14f, d => { Band(d, t => 260f + 150f * Mathf.Sin(t * .61f) + 80f * Mathf.Sin(t * 1.7f), t => .55f + .45f * Mathf.Sin(t * .47f + 1f), .55f); Band(d, t => 640f + 240f * Mathf.Sin(t * .83f + 2f), t => .10f + .10f * Mathf.Sin(t * .9f), .12f); }, true);
            Add("town", 16f, d => { Band(d, t => 180f, t => .25f, .8f); foreach (var a in new[] { 1.3f, 1.62f, 9.8f, 10.1f, 10.5f }) Tick(d, a, 420f + 60f * White(), .05f, .5f, .45f); for (var i = 0; i < 9; i++) { var a = 5.2f + i * .19f; Tick(d, a, 1900f, .012f, .18f, .7f); } Tick(d, 12.4f, 392f, .9f, .22f); Tick(d, 12.4f, 1044f, .4f, .10f); Tick(d, 13.7f, 392f, .9f, .18f); }, true, .5f);
            Add("fire", 7f, d => { Band(d, t => 130f + 40f * Mathf.Sin(t * 9f), t => .5f + .2f * Mathf.Sin(t * 5.3f), .9f); Band(d, t => 900f, t => .06f, .8f); var at = .1f; while (at < 6.9f) { Tick(d, at, 1400f + 1500f * (float)random.NextDouble(), .003f + .006f * (float)random.NextDouble(), .4f + .9f * (float)random.NextDouble(), .8f); at += .02f + .34f * Mathf.Pow((float)random.NextDouble(), 2f); } }, true);
            Add("boil", 4f, d => { var at = 0f; while (at < 3.9f) { var s = (int)(at * Rate); var f = 260f + 420f * (float)random.NextDouble(); var n = (int)(.05f * Rate); for (var i = 0; i < n && s + i < d.Length; i++) { var t = i / (float)Rate; d[s + i] += Mathf.Sin(6.283f * (f * t + f * 6f * t * t)) * Mathf.Sin(i / (float)n * Mathf.PI) * .5f; } at += .008f + .05f * (float)random.NextDouble(); } Band(d, t => 2400f, t => .10f, .9f); }, true);
            Add("bell", 2.6f, d => { foreach (var a in new[] { 0f, .24f, .46f, .74f, .98f }) foreach (var (f, l, k) in new[] { (1180f, .9f, .32f), (1770f, .5f, .22f), (2690f, .45f, .14f), (3950f, .25f, .08f) }) Tick(d, a, f, k, l * (1f - a * .5f)); });
            Add("ring", 3.2f, d => { for (var i = 0; i < 44; i++) { Tick(d, i * .032f, 1320f, .10f, .5f); Tick(d, i * .032f + .016f, 1570f, .10f, .5f); } }, false, .7f);
            Add("crank", 1.5f, d => { for (var i = 0; i < 6; i++) { Tick(d, i * .25f, 900f, .010f, .8f, .5f); Tick(d, i * .25f + .03f, 420f, .014f, .5f, .4f); } Band(d, t => 520f + 160f * Mathf.Sin(t * 8.37f), t => .20f + .16f * Mathf.Sin(t * 8.37f), .05f); }, true);
            Add("rope", 3f, d => Band(d, t => 330f + 40f * Mathf.Sin(t * 6f), t => .3f + .2f * Mathf.Sin(t * 12f), .25f), true, .5f);
            Add("pour", 1.3f, d => { Band(d, t => 700f + 900f * t, t => Mathf.Min(1f, t * 8f) * Mathf.Clamp01((1.2f - t) * 6f) * .4f, .35f); for (var a = .05f; a < 1.15f; a += .018f) Tick(d, a, 500f + 700f * a + 300f * White(), .014f, .22f); });
            Add("spoon", .7f, d => { Band(d, t => 3200f, t => Mathf.Exp(-t * 9f) * .5f, .8f); Tick(d, .30f, 3100f, .05f, .5f); Tick(d, .30f, 4700f, .03f, .3f); Tick(d, .42f, 3300f, .04f, .3f); });
            Add("hiss", 2.2f, d => Band(d, t => 5200f - 900f * t, t => Mathf.Min(1f, t * 20f) * Mathf.Exp(-t * 1.6f), .7f));
            Add("cup", .5f, d => { foreach (var (f, k) in new[] { (2350f, .06f), (3870f, .04f), (5400f, .025f) }) Tick(d, 0f, f, k, .5f); Tick(d, .05f, 2500f, .03f, .25f); });
            Add("copper", .7f, d => { foreach (var (f, k) in new[] { (980f, .10f), (1730f, .12f), (3120f, .06f) }) Tick(d, 0f, f, k, .5f); Tick(d, 0f, 300f, .01f, .6f, .8f); });
            Add("wood", .5f, d => { Tick(d, 0f, 190f, .03f, 1f, .35f); Tick(d, .07f, 260f, .025f, .6f, .4f); Tick(d, .16f, 220f, .02f, .35f, .4f); });
            Add("step1", .22f, d => { Tick(d, 0f, 92f, .022f, 1f, .25f); Tick(d, .012f, 240f, .008f, .4f, .7f); }); Add("step2", .30f, d => { Tick(d, 0f, 78f, .026f, 1f, .2f); Tick(d, .02f, 310f, .007f, .35f, .7f); Band(d, t => 620f + 500f * t, t => .10f * Mathf.Sin(Mathf.Clamp01(t / .25f) * 3.14f), .04f); });
            Add("paper", .5f, d => Band(d, t => 4300f, t => (Mathf.Exp(-Mathf.Pow((t - .10f) * 18f, 2f)) + .7f * Mathf.Exp(-Mathf.Pow((t - .30f) * 16f, 2f))) * (.6f + .4f * White()), .8f));
            Add("coin", .9f, d => { foreach (var a in new[] { 0f, .11f, .19f, .24f, .275f }) { Tick(d, a, 4180f, .07f, .5f * (1f - a * 2f)); Tick(d, a, 6240f, .04f, .4f * (1f - a * 2f)); } });
            Add("switch", .12f, d => { Tick(d, 0f, 1500f, .004f, 1f, .6f); Tick(d, .018f, 800f, .006f, .6f, .5f); });
            Add("sip", .9f, d => { Band(d, t => 2300f + 1200f * t, t => Mathf.Sin(Mathf.Clamp01(t / .45f) * 3.14f) * .5f * (.7f + .3f * White()), .5f); Tick(d, .62f, 130f, .04f, .5f, .3f); });
            Add("line", 5f, d => { Band(d, t => 1500f, t => .20f, .4f); Band(d, t => 420f, t => .5f * Mathf.Clamp01(Mathf.Sin(t * 1.4f)), .3f); for (var i = 0; i < d.Length; i++) d[i] += Mathf.Sin(i / (float)Rate * 50f * 6.283f) * .05f; Tick(d, 4.6f, 700f, .008f, 1.5f, .6f); });
            Add("low", 7f, d => { for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; d[i] = (Mathf.Sin(t * 55f * 6.283f) + .6f * Mathf.Sin(t * 58.3f * 6.283f) + .4f * Mathf.Sin(t * 110.6f * 6.283f)) * Mathf.Sin(Mathf.Clamp01(t / 7f) * 3.14f); } }, false, .55f);
            Tune("tune1", new[] { 0, 1, 4, 5, 7, -99, 5, 4, 5, 4, 1, 0, 1, -99, -99, 0, 7, 8, 7, 5, 4, -99, 5, 7, 5, 4, 1, 4, 0, -99, -99, -99, 12, 10, 8, 7, 8, -99, 7, 5, 7, 5, 4, 1, 4, -99, 1, 0, 1, 4, 5, 4, 1, 0, -2, 0, 0, -99, -99, 7, 0, -99, -99, -99 }, new[] { 0, 0, 1, 0, 0, 5, 1, 0, 0, 5, 0, 1, 1, 0, 0, 0 }, .30f, false);
            Tune("tune2", new[] { 0, -99, 3, 5, 7, -99, 8, 7, 5, -99, 3, 2, 3, -99, 0, -99, 7, -99, 10, 12, 10, -99, 8, 7, 8, -99, 7, 5, 7, -99, -99, -99, 12, -99, 14, 15, 14, 12, 11, 12, 8, -99, 7, 5, 3, -99, 2, 0, 2, 3, 5, 3, 2, -99, -1, -99, 0, -99, -99, -99, 0, -99, -99, -99 }, new[] { 0, 0, 5, 0, 0, 5, 0, 7, 0, 7, 5, 0, 7, 7, 0, 0 }, .38f, true);
        }
    }
}
