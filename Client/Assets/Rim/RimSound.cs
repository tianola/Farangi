using System;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>Every sound is worked out when the corner opens: wind in the leaves, drops, ropes, the deep humming, a voice in a handset.</summary>
    public sealed class RimSound : MonoBehaviour
    {
        private const int Rate = 22050; public Transform Ears, Water, Bridge, Bell; private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(); private readonly AudioSource[] _pool = new AudioSource[10]; private int _next; private float _drop = 2f, _call = 9f, _creak = 5f; private System.Random _random = new System.Random(7);

        private void Awake()
        {
            Compose(); for (var i = 0; i < _pool.Length; i++) _pool[i] = Source("One", null, 16f, 1f); Loop("leaves", Ears, .34f, 1f, 0f); Loop("deep", null, .55f, 70f, .75f).transform.position = new Vector3(0f, -16f, 17f); if (Water != null) { var s = Loop("water", null, .5f, 26f, 1f); s.transform.position = Water.position; }
        }
        private AudioSource Source(string name, AudioClip clip, float far, float space) { var s = new GameObject("Sound " + name).AddComponent<AudioSource>(); s.transform.SetParent(transform, false); s.clip = clip; s.playOnAwake = false; s.spatialBlend = space; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = .8f; s.maxDistance = far; s.dopplerLevel = 0f; return s; }
        private AudioSource Loop(string clip, Transform at, float volume, float far, float space) { var s = Source(clip, _clips[clip], far, space); if (at != null) s.transform.SetParent(at, false); s.loop = true; s.volume = volume; s.Play(); _loops.Add((s, volume)); return s; }
        private void At(string clip, Vector3 p, float volume, float far = 16f, float pitch = 1f) { if (_hush > .9f && clip != "breath") volume *= .06f; var s = _pool[_next++ % _pool.Length]; s.transform.position = p; s.maxDistance = far; s.pitch = pitch * UnityEngine.Random.Range(.93f, 1.07f); s.PlayOneShot(_clips[clip], volume); }

        /// <summary>Whoever has a better footstep plays it and answers true.</summary>
        public Func<bool, float, bool> Foot;
        public void Step(bool wood, float speed) { if (Foot != null && Foot(wood, speed)) return; At(wood ? "plank" : "moss" + UnityEngine.Random.Range(0, 3), Ears.position + Ears.forward * 2f + Vector3.down, wood ? .5f : .42f, 12f); if (UnityEngine.Random.value < .35f) At("bell", Ears.position + Ears.forward * 2f, .05f + .02f * speed, 10f); }
        public void Hop(Vector3 p) => At("hop", p, .35f, 9f); public void Card(Vector3 p) => At("card", p, .55f, 13f); public void Call() => At("voice", Ears.position + Ears.forward, .7f, 9f);

        /// <summary>Two notes between the fingers.</summary>
        public void Whistle(Vector3 p) => At("whistle", p, .55f, 40f);
        /// <summary>The same two notes coming back later. When somebody only imitates it, they come back a little too low.</summary>
        public void Echo(Vector3 p, bool false_) { var s = _pool[_next++ % _pool.Length]; s.transform.position = p; s.maxDistance = 60f; s.pitch = false_ ? .84f : 1f; s.clip = _clips["echo"]; s.volume = .8f * (1f - .9f * _hush); s.PlayDelayed(.7f); }
        public void Cloth(Vector3 p, bool open) => At("cloth", p, open ? .7f : .35f, 14f, open ? 1f : 1.3f);
        /// <summary>How hard it blows through the gorge, 0 to 1.</summary>
        public float Gale; private float _gale; private AudioSource _song;
        public void Song(bool on, Vector3 p, float step) { if (_song == null) { if (!on) return; _song = Source("song", _clips["song"], 34f, 1f); _song.loop = true; _song.volume = 0f; _song.Play(); } _song.transform.position = p; _song.volume = Mathf.MoveTowards(_song.volume, on ? .6f : 0f, step * .3f); if (!on && _song.volume <= 0f && _song.isPlaying) _song.Pause(); else if (on && !_song.isPlaying) _song.UnPause(); }

        /// <summary>A handle that has not been moved for years, then the wheel it holds.</summary>
        public void Lever(Vector3 p) { At("plank", p, .9f, 20f, .55f); At("creak", p, .6f, 26f, .7f); At("creak", p + Vector3.up * 4f, .5f, 40f, .45f); }
        /// <summary>A voice that somebody has learned by heart.</summary>
        public void Voice(Vector3 p) => At("voice", p, .8f, 22f, 1.12f);

        private int _layer; private float _hush, _breath; private readonly List<(AudioSource, float)> _loops = new List<(AudioSource, float)>();
        /// <summary>What can be heard at a depth. On the sea nothing makes a sound, except whoever walks behind.</summary>
        public void Place(int layer, Transform behind, float step)
        {
            _layer = layer; _hush = Mathf.MoveTowards(_hush, layer == 5 ? 1f : 0f, step * .5f); _gale = Mathf.MoveTowards(_gale, Gale, step * .3f); foreach (var (s, v) in _loops) s.volume = v * (1f - _hush) * (s.clip == _clips["leaves"] ? 1f + 1.2f * _gale : 1f); if (behind == null || (_breath -= step) > 0f) return; _breath = 3.6f; At("breath", behind.position + Vector3.up * 1.3f, .5f, 14f);
        }

        private void Update()
        {
            if (_layer == 5) return; if (_layer == 4) _creak -= Time.deltaTime * 2f; if (_layer == 3) _call -= Time.deltaTime * .6f;
            if ((_drop -= Time.deltaTime) < 0f) { _drop = UnityEngine.Random.Range(.8f, 4.5f); var d = UnityEngine.Random.insideUnitSphere * 7f; d.y = -1.5f; At("drop", Ears.position + d, .22f, 14f, UnityEngine.Random.Range(.7f, 1.5f)); }
            if ((_creak -= Time.deltaTime) < 0f) { _creak = UnityEngine.Random.Range(6f, 14f); At("creak", Ears.position + new Vector3(UnityEngine.Random.Range(-6f, 6f), 2f, 6f), .28f, 22f); }
            if ((_call -= Time.deltaTime) < 0f) { _call = UnityEngine.Random.Range(16f, 34f); At("beast", new Vector3(UnityEngine.Random.Range(-8f, 8f), _layer < 3 ? -14f : Ears.position.y - 18f, 20f), _layer < 3 ? .7f : .4f, 60f, UnityEngine.Random.Range(.8f, 1.15f)); }
        }

        private float White() => (float)_random.NextDouble() * 2f - 1f;
        private void Add(string name, float seconds, Action<float[]> fill, bool loop = false, float peak = .8f)
        {
            var recorded = Resources.Load<AudioClip>("GorgeSound/Rim/" + name); if (recorded != null) { _clips[name] = recorded; return; }
            var data = new float[(int)(seconds * Rate)]; fill(data); if (loop) { var n = Rate / 2; var kept = data.Length - n; for (var i = 0; i < n; i++) { var k = i / (float)n; data[i] = data[i] * Mathf.Sqrt(k) + data[kept + i] * Mathf.Sqrt(1f - k); } Array.Resize(ref data, kept); }
            var top = 1e-4f; foreach (var v in data) top = Mathf.Max(top, Mathf.Abs(v)); for (var i = 0; i < data.Length; i++) data[i] *= peak / top; var clip = AudioClip.Create(name, data.Length, 1, Rate, false); clip.SetData(data, 0); _clips[name] = clip;
        }
        private void Band(float[] d, Func<float, float> pitch, Func<float, float> loud, float width) { float low = 0f, band = 0f; for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; var f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(.22f, pitch(t) / Rate)); var high = White() - low - width * band; band += f * high; low += f * band; d[i] += band * loud(t); } }
        private void Tick(float[] d, float at, float pitch, float fall, float loud, float noise = 0f) { var s = (int)(at * Rate); for (var i = 0; i < fall * 6f * Rate && s + i < d.Length; i++) { var t = i / (float)Rate; d[s + i] += (Mathf.Sin(t * pitch * 6.28318f) * (1f - noise) + White() * noise) * Mathf.Exp(-t / fall) * loud; } }

        private void Compose()
        {
            Add("leaves", 16f, d => { Band(d, t => 2600f + 900f * Mathf.Sin(t * .7f), t => .16f + .15f * Mathf.Sin(t * .43f + 1f) * Mathf.Sin(t * .27f), .8f); Band(d, t => 300f + 120f * Mathf.Sin(t * .5f), t => .40f + .3f * Mathf.Sin(t * .39f), .6f); for (var a = .5f; a < 15f; a += .4f + 1.6f * (float)_random.NextDouble()) Tick(d, a, 3800f + 900f * White(), .006f, .06f, .4f); }, true, .6f);
            Add("deep", 20f, d => { for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; d[i] = (Mathf.Sin(t * 41f * 6.283f) + .7f * Mathf.Sin(t * 43.6f * 6.283f) + .35f * Mathf.Sin(t * 82.4f * 6.283f + 2f * Mathf.Sin(t * .8f)) + .16f * Mathf.Sin(t * 164f * 6.283f + 3f * Mathf.Sin(t * .5f)) * Mathf.Max(0f, Mathf.Sin(t * .31f))) * (.6f + .4f * Mathf.Sin(t * .23f)); } Band(d, t => 150f + 60f * Mathf.Sin(t * .3f), t => .5f, .7f); }, true, .6f);
            Add("water", 6f, d => { Band(d, t => 1500f, t => .5f, .9f); Band(d, t => 4200f, t => .25f + .08f * Mathf.Sin(t * 7f), .9f); }, true, .5f);
            for (var k = 0; k < 3; k++) { var q = k; Add("moss" + k, .26f, d => { Band(d, t => 520f + q * 130f + 900f * t, t => Mathf.Sin(Mathf.Clamp01(t / .19f) * 3.14f) * .5f, .5f); Tick(d, .01f, 74f + q * 9f, .022f, .7f, .15f); Tick(d, .07f + q * .01f, 1900f, .004f, .12f, .8f); }); }
            Add("plank", .4f, d => { Tick(d, 0f, 128f, .035f, 1f, .2f); Tick(d, .015f, 330f, .014f, .5f, .3f); Tick(d, .12f, 610f, .02f, .10f, .2f); }); Add("bell", 1.2f, d => { foreach (var (f, k, l) in new[] { (2350f, .22f, .6f), (3520f, .15f, .4f), (5610f, .08f, .25f) }) Tick(d, 0f, f, k, l); });
            Add("hop", .22f, d => { Tick(d, 0f, 210f, .02f, .8f, .2f); Band(d, t => 1300f, t => .2f * Mathf.Exp(-t * 26f), .6f); }); Add("card", .7f, d => { Band(d, t => 1700f + 900f * t, t => Mathf.Exp(-Mathf.Pow((t - .15f) * 13f, 2f)) + .6f * Mathf.Exp(-Mathf.Pow((t - .42f) * 15f, 2f)), .7f); Tick(d, .5f, 180f, .02f, .8f, .4f); });
            Add("drop", .5f, d => { for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; d[i] = Mathf.Sin(6.283f * (900f * t + 2600f * t * t)) * Mathf.Exp(-t * 26f); } }); Add("creak", 1.6f, d => { for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; var f = 95f + 46f * Mathf.Sin(t * 2.6f); d[i] = (Mathf.Repeat(t * f, 1f) < .16f ? 1f : -.12f) * Mathf.Sin(Mathf.Clamp01(t / 1.6f) * 3.14f); } var was = 0f; for (var i = 0; i < d.Length; i++) { was += (d[i] - was) * .22f; d[i] = was; } });
            Add("beast", 5f, d => { for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; var f = 118f + 42f * Mathf.Sin(t * 1.25f) - 7f * t; var p = t * f * 6.283f; d[i] = (Mathf.Sin(p) + .5f * Mathf.Sin(p * 2.02f) + .25f * Mathf.Sin(p * 3.01f)) * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t / 5f) * 3.14f), 2f) * (.8f + .2f * Mathf.Sin(t * 31f)); } }, false, .6f);
            void Blow(float[] d, float at, float from, float to, float long_, float loud) { var s = (int)(at * Rate); var p = 0f; for (var i = 0; i < long_ * Rate && s + i < d.Length; i++) { var k = i / (long_ * Rate); p += Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)) * (1f + .006f * Mathf.Sin(k * long_ * 38f)) / Rate; d[s + i] += (Mathf.Sin(p * 6.283f) + .08f * Mathf.Sin(p * 12.566f) + .05f * White()) * Mathf.Sin(Mathf.Clamp01(k * 1.02f) * 3.14f) * loud; } }
            Add("whistle", .95f, d => { Blow(d, 0f, 1180f, 1240f, .3f, .8f); Blow(d, .32f, 1300f, 1780f, .55f, 1f); }); Add("echo", 2.6f, d => { for (var k = 0; k < 4; k++) { Blow(d, k * .42f, 1180f, 1240f, .3f, .7f * Mathf.Pow(.45f, k)); Blow(d, .32f + k * .42f, 1300f, 1780f, .55f, Mathf.Pow(.45f, k)); } var was = 0f; for (var i = 0; i < d.Length; i++) { was += (d[i] - was) * .3f; d[i] = was; } }, false, .6f);
            Add("cloth", .8f, d => { Band(d, t => 420f + 900f * Mathf.Exp(-t * 9f), t => Mathf.Exp(-t * 6f) + .3f * Mathf.Max(0f, Mathf.Sin(t * 46f)) * Mathf.Exp(-t * 3.5f), .6f); Tick(d, .01f, 92f, .03f, .9f, .3f); });
            // Eight bars that nobody taught her: a hummed line with a slow shake, over a held note.
            Add("song", 24.5f, d => { var line = new[] { (0, 2f), (1, 1f), (3, 2f), (4, 3f), (3, 1f), (1, 1f), (0, 3f), (-2, 1f), (0, 2f), (3, 1f), (6, 2f), (4, 2f), (3, 1f), (1, 2f), (0, 4f) }; var a = 0f; foreach (var (step, beats) in line) { var f = 220f * Mathf.Pow(2f, step / 12f); var s = (int)(a * Rate); var l = beats * .84f; for (var i = 0; i < l * Rate * 1.08f && s + i < d.Length; i++) { var t = i / (float)Rate; var q = t * f + .9f * Mathf.Sin(t * 5.2f * 6.283f) * Mathf.Min(1f, t) * .35f; var loud = Mathf.Min(1f, t * 7f) * Mathf.Min(1f, Mathf.Max(0f, l * 1.08f - t) * 6f); d[s + i] += (Mathf.Sin(q * 6.283f) + .42f * Mathf.Sin(q * 12.566f) + .16f * Mathf.Sin(q * 18.85f)) * loud; } a += l; } for (var i = 0; i < d.Length; i++) { var t = i / (float)Rate; d[i] += .22f * Mathf.Sin(t * 110f * 6.283f) * (.7f + .3f * Mathf.Sin(t * .9f)) + .012f * White(); } }, true, .5f);
            Add("breath", 2.4f, d => { Band(d, t => 700f + 500f * Mathf.Sin(t * 2.2f), t => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.6f)), 2f) * (t < 1.2f ? .5f : .8f), .7f); }, false, .4f);
            Add("voice", 4.6f, d => { Band(d, t => 1500f, t => .10f, .4f); var a = .3f; while (a < 4f) { var f = 150f + 60f * (float)_random.NextDouble(); var l = .07f + .11f * (float)_random.NextDouble(); var o = 500f + 1200f * (float)_random.NextDouble(); var s = (int)(a * Rate); for (var i = 0; i < l * Rate && s + i < d.Length; i++) { var t = i / (float)Rate; d[s + i] += (Mathf.Repeat(t * f, 1f) - .5f) * Mathf.Sin(t * o * 6.283f) * Mathf.Sin(t / l * 3.14f) * 1.3f; } a += l + .03f + (_random.NextDouble() < .2 ? .35f : 0f); } });
        }
    }
}
