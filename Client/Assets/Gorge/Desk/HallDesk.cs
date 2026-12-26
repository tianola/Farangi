using System;
using System.Threading.Tasks;
using StorybookFarm.Native;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The machine in the rock, heard through one sound desk: eight layers, each under its own fader, all on the clock of the farm. It joins the
    /// gorge as a view without a scene. The layers are worked out while the hall is loading and thrown away when the hall is.
    /// </summary>
    public sealed class HallDesk : GorgeLevelView
    {
        private const float Loud = .5f, Drift = .25f; private const string Hall = "rave";
        private static readonly string[] Names = { "kick", "broken", "bass", "metal", "acid", "mental", "voices", "heart" };

        /// <summary>What the hands at the desk add to the mix: from only the low (-1) to only the high (1), and how many seconds the right wall comes after the left.</summary>
        public float Tone, Delay;
        /// <summary>Metres from the ears to the two walls of speakers. Only their difference is heard.</summary>
        public float Left, Right;
        public DeskVoice Voice { get; private set; } public bool Open => _desk != null; public bool Rust => _desk != null && _desk.Native;

        private readonly float[] _mix = new float[GorgeMusic.Count]; private GorgeClient _client; private SoundDesk _desk; private Task<SoundDesk> _making; private double _was = -1; private float _still; private int _rate; private bool _changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join()
        {
            var client = FindAnyObjectByType<GorgeClient>(); if (client == null || client.Look == null) return;
            var hall = new GameObject("Hall desk").AddComponent<HallDesk>(); hall._client = client; hall.Voice = hall.gameObject.AddComponent<DeskVoice>(); client.Look.Add(hall);
        }

        // Another pair of headphones may want another number of frames a second.
        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Changed;
        private void OnDisable() { AudioSettings.OnAudioConfigurationChanged -= Changed; Away(); }
        private void Changed(bool device) => _changed = true;

        public override void Show(Vector3 at, float step)
        {
            if (_changed) { _changed = false; if (AudioSettings.outputSampleRate != _rate) Away(); else if (_desk != null) Voice.Play(_desk, _rate); }
            var near = 0f; foreach (var r in Game.Place.Realms) if (r.Level.Id == Hall) near = Mathf.Max(near, Deep(r, at));
            if (near <= 0f && _client.Look.Stream != null && _client.Look.Stream.View(Hall) == null) { Away(); return; }
            if (_desk == null) { Make(); return; }

            // A clock that stands still is a paused game: the faders go down and the music waits where it is.
            var now = Game.Now; _still = now == _was ? _still + step : 0f; _was = now; var runs = _still < .1f;
            var due = (long)(now * _rate); if (runs && Math.Abs(Voice.At - due) > Drift * _rate) Voice.Seek(due);
            GorgeMusic.Levels(Game.BarNow, _mix); if (Game.MixNow != null) GorgeMusic.Mixed(Game.MixNow, _mix);
            var knobs = new DeskKnobs { Tone = Tone, Delay = Delay, Left = Left, Right = Right }; if (runs && !Game.Quiet) for (var i = 0; i < SoundDesk.Loops; i++) knobs[i] = _mix[i] * near * Loud; _desk.Turn(knobs);
        }

        // Realm.Weight fades in from the lower border too, and people stand a metre above it. A floor is no way out, so it does not count here.
        private static float Deep(Realm r, Vector3 at) => at.y < r.Low.y ? 0f : r.Weight(new P3(at.x, Mathf.Max(at.y, r.Low.y + r.Soft), at.z));

        // A recorded layer is used when there is one that can be read, else the layer is worked out. Either way beside the game, so no picture waits for it.
        private void Make()
        {
            if (_making == null)
            {
                _rate = AudioSettings.outputSampleRate; var rate = _rate; var recorded = new float[SoundDesk.Loops][]; for (var i = 0; i < recorded.Length; i++) recorded[i] = Recorded(i);
                _making = Task.Run(() =>
                {
                    var desk = new SoundDesk(rate); try { for (var i = 0; i < SoundDesk.Loops; i++) if (!desk.Load(i, recorded[i] ?? NativeMusic.Make(i))) throw new InvalidOperationException("the desk refused layer " + i); return desk; } catch { desk.Dispose(); throw; }
                });
            }
            if (!_making.IsCompleted) return; var made = _making; if (made.IsFaulted) { if (!_told) { _told = true; Debug.LogError("[Gorge] the hall stays silent: " + made.Exception.GetBaseException().Message); } return; }
            _making = null; _desk = made.Result; Voice.Seek((long)(Game.Now * _rate)); Voice.Play(_desk, _rate); Debug.Log($"[Gorge] the desk of the hall is on, in {(_desk.Native ? "Rust" : "C#, because the library is " + NativeCore.Why)}, {_rate} frames a second");
        }
        private bool _told;

        private static float[] Recorded(int layer)
        {
            var clip = Resources.Load<AudioClip>("GorgeSound/Levels/rave/" + layer + "_" + Names[layer]); if (clip == null) return null;
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.channels != 1 || clip.samples != GorgeMusic.Length || clip.frequency != GorgeMusic.Rate) { Debug.Log($"[Gorge] layer {layer} cannot be read ({clip.loadType}, {clip.samples} samples), so it is worked out"); return null; }
            var data = new float[clip.samples]; return clip.GetData(data, 0) ? data : null;
        }

        // The sound thread may still be inside the desk; the desk waits for it before it goes.
        private void Away()
        {
            if (_making != null) { _making.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) t.Result.Dispose(); else _ = t.Exception; }); _making = null; }
            _told = false; if (_desk == null) return; if (Voice != null) Voice.Play(null, _rate); _desk.Dispose(); _desk = null;
        }
    }
}
