using System;
using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Makes the recorded sounds heard. It joins the gorge as a view without a scene of its own, so it gets every frame
    /// and every event without a line in anybody else's file.
    /// </summary>
    public sealed class GorgeAudio : GorgeLevelView
    {
        private static readonly string[] Places = { "farm", "town", "fronts", "forest", "stage", "sea", "bottom" };
        private const float Fade = .5f, StemVolume = .5f, Drift = .25f;

        private GorgeClient _client; private Vector3 _at; private int _place; private double _was; private float _still; private bool _walked;
        private readonly AudioSource[] _air = new AudioSource[7], _music = new AudioSource[7], _stems = new AudioSource[GorgeMusic.Count];
        private readonly AudioSource[] _pool = new AudioSource[12]; private int _next;
        private readonly float[] _mix = new float[GorgeMusic.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Join()
        {
            var client = FindAnyObjectByType<GorgeClient>(); if (client == null || client.Look == null) return;
            var audio = new GameObject("Recorded sounds").AddComponent<GorgeAudio>(); audio._client = client; client.Look.Add(audio);
        }

        public override void Begin(GorgeLook look, GorgeGame game)
        {
            base.Begin(look, game); look.Trod -= Step; look.Trod += Step;
        }

        public override void Show(Vector3 at, float step)
        {
            _at = at; var p = new P3(at.x, at.y, at.z); _place = Mathf.Clamp(Game.Place.LayerAt(p), 0, Places.Length - 1);
            var hall = 0f; foreach (var r in Game.Place.Realms) if (r.Level.Id == "rave") hall = Mathf.Max(hall, r.Weight(p));
            for (var i = 0; i < Places.Length; i++)
            {
                var here = i == _place ? 1f - hall : 0f; var place = Places[i];
                Bed(ref _air[i], () => GorgeSounds.Air(place), here * (place == "sea" ? .18f : .5f), step);
                Bed(ref _music[i], () => GorgeSounds.Music(place), here * (place == "stage" ? .6f : .32f), step);
            }
            Hall(hall, step);
        }

        // A sound that stays: it is loaded the first time it is wanted and stops when nothing of it is left.
        private void Bed(ref AudioSource source, Func<AudioClip> clip, float wanted, float step)
        {
            if (source == null)
            {
                if (wanted <= 0f) return; var found = clip(); if (found == null) return;
                Debug.Log("[Gorge] hears " + found.name); source = Source(0f); source.clip = found; source.loop = true; source.volume = 0f;
            }
            source.volume = Mathf.MoveTowards(source.volume, wanted, Fade * step);
            if (source.volume > 0f && !source.isPlaying) source.Play(); else if (source.volume <= 0f && wanted <= 0f && source.isPlaying) source.Stop();
        }

        // The eight layers of the machine run together and follow the clock of the farm, which is also what the fights count.
        private void Hall(float near, float step)
        {
            if (near <= 0f) { foreach (var s in _stems) if (s != null && s.isPlaying) s.Stop(); return; }
            if (_stems[0] == null) Debug.Log("[Gorge] hears the hall");
            if (_stems[0] == null) for (var i = 0; i < _stems.Length; i++) { _stems[i] = Source(0f); _stems[i].loop = true; _stems[i].volume = 0f; _stems[i].clip = GorgeSounds.Stem(i) ?? Made(i); }

            // In a pause the clock stands still, and so does the machine.
            _still = Game.Now == _was ? _still + step : 0f; _was = Game.Now;
            if (_still > .3f) { foreach (var s in _stems) if (s.isPlaying) s.Pause(); return; }

            var length = GorgeMusic.Bars * (double)GorgeMusic.BarTime; var due = Game.Now % length;
            var off = _stems[0].isPlaying ? Math.Abs(_stems[0].timeSamples / (double)_stems[0].clip.frequency - due) : length;
            if (Math.Min(off, length - off) > Drift)
            {
                var start = AudioSettings.dspTime + .1;
                foreach (var s in _stems) { s.Stop(); s.timeSamples = (int)((due + .1) % length * s.clip.frequency) % s.clip.samples; s.PlayScheduled(start); }
            }

            GorgeMusic.Levels(Game.BarNow, _mix); if (Game.MixNow != null) GorgeMusic.Mixed(Game.MixNow, _mix);
            for (var i = 0; i < _stems.Length; i++) _stems[i].volume = Mathf.MoveTowards(_stems[i].volume, Game.Quiet ? 0f : _mix[i] * near * StemVolume, 4f * step);
        }

        private static AudioClip Made(int layer)
        {
            var data = GorgeMusic.Make(layer); var clip = AudioClip.Create("layer " + layer, data.Length, 1, GorgeMusic.Rate, false); clip.SetData(data, 0); return clip;
        }

        // What a floor of the map sounds like under a shoe.
        private static string Material(string ground)
        {
            switch (ground)
            {
                case "moss": return "moss";
                case "rock": case "hall": return "stone";
                case "planks": case "stairs": case "home": case "jetty": return "plank";
                case "bridge": case "stage": return "hollowplank";
                case "grid": case "catwalk": case "scaffold": return "grate";
                case "nest": case "bough": return "bark";
                case "flesh": return "sap";
                case "hole": return "scree";
                default: return "dirt";
            }
        }

        // A foot that comes down and one that pushes off are two sounds. A walk only whispers when it lets go.
        private void Step(GorgeFootEvent e, bool own)
        {
            var land = e.Kind == GorgeFootKind.Land; var running = e.Speed > (GorgeWalk.Pace + GorgeWalk.Run) * .5f; var material = Material(e.Surface.Ground);
            var clip = GorgeSounds.Foot(material, land ? "land" : "push", running); if (clip == null) return;
            if (own && !_walked) { _walked = true; Debug.Log("[Gorge] hears feet on " + material); }
            Play(clip, new Vector3(e.Surface.At.x, e.Surface.At.y + .1f, e.Surface.At.z), (land ? .25f : .12f) + .5f * e.Force, !own);
        }

        private void Drop(GorgeEvent e)
        {
            var own = e.who != null && e.who == _client.Link.Me; var floor = Game.Ground.Under(e.at.x, e.at.y, e.at.z, out _);
            var clip = GorgeSounds.Foot(Material(floor?.Look), "drop", false); if (clip != null) Play(clip, new Vector3(e.at.x, e.at.y + .1f, e.at.z), e.kind == "land" ? .85f : .5f, !own);
        }

        public override void Happened(GorgeEvent e)
        {
            if (e.kind == "land" || e.kind == "touch") { Drop(e); return; }
            var sound = Name(e); if (sound == null) return;
            var clip = GorgeSounds.Any(sound); if (clip == null) return;
            var own = e.who != null && e.who == _client.Link.Me; var nowhere = e.at.x == 0f && e.at.y == 0f && e.at.z == 0f;
            var volume = e.kind == "oarIn" || e.kind == "oarOut" || e.kind == "hull" ? .2f + .6f * Mathf.Clamp01(e.loud) : .7f;
            Play(clip, new Vector3(e.at.x, e.at.y + 1f, e.at.z), volume, !own && !nowhere);
        }

        // Paper, whistle, echo, landing, voices and being caught already have their sound in RimSound.
        private static string Name(GorgeEvent e)
        {
            switch (e.kind)
            {
                case "did": return Deed(e.key);
                case "clank": case "parry": case "block": case "hurt": case "bent": case "slam": return "Fight/foe_hit";
                case "wind": case "giantUp": case "twinSeen": return "Fight/foe_call";
                case "robbed": case "stolen": case "tookAway": return "Fight/foe_steal";
                case "foeDown": case "giantDown": case "backAgain": case "untwinned": return "Fight/taken_back";
                case "ghost": return "Abilities/brush";
                case "right": case "whole": return "Abilities/beat_good";
                case "wrong": case "pressed": return "Abilities/beat_miss";
                case "learn": case "uncover": return "Ui/page";
                case "missed": case "late": return "Ui/no";
                case "carStop": return "Things/cable_brake";
                case "hoistTop": return "Things/basket";
                case "oarIn": return "Hands/oar_in";
                case "oarOut": return "Hands/oar_out";
                case "hull": return "Hands/oarlock";
                case "bail": return "Hands/bucket_splash";
                case "moor": case "castOff": return "Hands/rope_grab";
                default: return null;
            }
        }

        private static string Deed(string verb)
        {
            switch (verb)
            {
                case "sow": return "Things/sow";
                case "water": case "fill": return "Things/pour";
                case "pick": return "Things/pick";
                case "cook": case GorgeGame.Cut: return "Things/cut";
                case "eat": case "dose": return "Things/munch";
                case "drink": return "Things/sip";
                case "take": return "Things/chest_open";
                case "put": return "Things/chest_shut";
                case "sleep": return "Things/bed";
                case "buy": case "sell": case "pay": return "Ui/coin";
                case "grab": case "load": case "unload": case "takeParcel": case "deliver": case "feed": return "Things/basket";
                case "send": return "Things/cable_brake";
                case "pass": return "Things/door_open";
                case "answer": return "Things/handset";
                case "lever": return "Abilities/stage_lever";
                case "build": return "Things/hammer";
                case "read": return "Ui/page";
                case "mix": return "Ui/tick";
                default: return null;
            }
        }

        private void Play(AudioClip clip, Vector3 at, float volume, bool placed)
        {
            var s = _pool[_next] != null ? _pool[_next] : _pool[_next] = Source(0f); _next = (_next + 1) % _pool.Length;
            s.transform.position = at; s.spatialBlend = placed ? 1f : 0f; s.pitch = UnityEngine.Random.Range(.96f, 1.04f); s.clip = clip; s.volume = volume; s.Play();
        }

        private AudioSource Source(float spatial)
        {
            var go = new GameObject("source"); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = spatial; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3f; s.maxDistance = 35f; return s;
        }
    }
}
