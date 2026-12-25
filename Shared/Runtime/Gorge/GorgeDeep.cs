using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    // What lives below the fronts: voices that are not whose they sound, somebody on the fog, levers, and the rope at the bottom.
    public sealed partial class GorgeGame
    {
        public const string Cut = "cut", Tug = "tug", Lamp = "lampOfHome"; public const float VoiceFar = 11f, VoiceClose = 2.6f, VoicePatience = 9f, VoiceEvery = 13f, OtherPace = 1.2f; public const int Lines = 6, Head = 30;
        private readonly List<P3> _trail = new List<P3>(); private readonly Dictionary<string, string> _choice = new Dictionary<string, string>();

        /// <summary>"cut", "tug", or null while the rope still hangs as it was.</summary>
        public string Ending => State.Has("end." + Cut) ? Cut : State.Has("end." + Tug) ? Tug : null;
        public bool Open(string car) { var c = Place.Car(car); return c != null && (!c.Opened || State.Has("on." + car)); }

        private static string Shut(string car) => GorgeText.Has("no.still." + car) ? "no.still." + car : "no.carStill";

        // The deep is not walked in one day. What somebody saw or touched there is ready the next morning, as if a crew worked at night.
        private void Seen() { if (!State.Has("backstage") && Here.Any(p => GorgePlace.LayerAt(p.body.y) == 4)) State.Flag("backstage"); }

        private GorgeReply Lever(PlayerState p, string target)
        {
            if (At(p, target, "lever") is not { } s) return GorgeReply.No("no.far"); if (State.Has("on." + s.Data) || State.Has("rung") && s.Id == "bell") return GorgeReply.No("no.leverDone"); if (s.Id == "bell") { State.Flag("rung"); return GorgeReply.Yes("yes.rung"); } State.Flag("on." + s.Data); return GorgeReply.Yes("yes.on." + s.Data);
        }

        // ---- the forest ----

        private static bool Meal(string id) { var k = GorgeItems.Of(id)?.Kind; return k == "food" || k == "crop"; }
        private static string Cheapest(PlayerState p) => p.basket.Where(s => Meal(s.id)).OrderBy(s => GorgeItems.Of(s.id).Price).FirstOrDefault()?.id;

        // It calls whoever comes near. Food from the farm makes it quiet for the day; whoever stands there with empty hands loses a little hearing.
        private void Voices()
        {
            foreach (var v in State.voices)
            {
                if (v.quiet) continue; var at = Place.Spot(v.id).At; PlayerState near = null; var least = VoiceFar; foreach (var p in State.players) { if (!p.here || p.body.mode == Mode.Sleep) continue; var far = (p.body.At - at).Length; if (far < least) { least = far; near = p; } }
                if (near == null) { v.near = 0f; v.wait = MathF.Min(v.wait, 2f); continue; } v.wait -= Tick; if (v.wait <= 0f) { v.wait = VoiceEvery; Tell("voice", near, at, "voice." + State.Roll(Lines)); }
                v.near = least < VoiceClose ? v.near + Tick : 0f; if (v.near < VoicePatience) continue; v.quiet = true; near.body.loss[Sense.Sound] = MathF.Min(1f, near.body.loss[Sense.Sound] + .2f); Revision++; Tell("mimicked", near, at);
            }
        }

        private GorgeReply Feed(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "mimic") == null) return GorgeReply.No("no.far"); var v = State.voices.First(x => x.id == a.target); if (v.quiet) return GorgeReply.No("no.quiet"); if (!Meal(a.item) || GorgeItems.Count(p.basket, a.item) < 1) return GorgeReply.No("no.foodForIt");
            GorgeItems.Add(p.basket, a.item, -1); GorgeItems.Add(GorgeItems.Fits(p.basket, "echoPod") ? p.basket : State.chest, "echoPod"); v.quiet = true; return GorgeReply.Yes("yes.feed");
        }

        // ---- the sea ----

        // It walks in somebody's steps, slowly and always. Standing still lets it come.
        private void Other()
        {
            var o = State.other; if (Ending == Cut || o.met == State.day) { Gone(o); return; } bool Out(PlayerState p) => p != null && p.here && p.body.mode != Mode.Sleep && GorgePlace.LayerAt(p.body.y) == 5;
            var who = Find(o.of); if (!Out(who)) { Gone(o); who = State.players.FirstOrDefault(Out); if (who == null) return; o.of = who.key; }
            var b = who.body; if (_trail.Count == 0 || (_trail[_trail.Count - 1] - b.At).Length > .35f) _trail.Add(b.At); if (!o.on) { if (_trail.Count < Head) return; o.on = true; o.at = _trail[0]; _trail.RemoveAt(0); Tell("other", who, o.at); }
            for (var left = OtherPace * Tick; left > 0f && _trail.Count > 1;) { var to = _trail[0] - o.at; var far = to.Length; if (far > .01f) o.yaw = MathF.Atan2(to.x, to.z) * 180f / MathF.PI; if (far <= left || far > 4f) { o.at = _trail[0]; _trail.RemoveAt(0); left -= far; } else { o.at += new P3(to.x * left / far, to.y * left / far, to.z * left / far); left = 0f; } }
            if (b.mode != Mode.Walk || (b.At - o.at).Length > 1.1f) return;
            var best = who.basket.Where(s => GorgeItems.Of(s.id)?.Kind == "find" && s.id != Lamp).OrderByDescending(s => GorgeItems.Of(s.id).Price).FirstOrDefault(); if (best != null) { GorgeItems.Add(o.kept, best.id); GorgeItems.Add(who.basket, best.id, -1); }
            b.loss[Sense.Faces] = MathF.Min(1f, b.loss[Sense.Faces] + .25f); o.met = State.day; Tell(best == null ? "met" : "metTook", who, o.at, best?.id); Gone(o); Revision++;
        }
        private void Gone(DoubleState o) { o.on = false; o.of = null; _trail.Clear(); }

        // ---- the bottom ----

        // Everybody who stands at the bottom has to want the same.
        private GorgeReply End(PlayerState p, GorgeAct a, string how)
        {
            if (At(p, a.target, "rope") == null) return GorgeReply.No("no.far"); if (Ending != null) return GorgeReply.No("no.ended"); _choice[p.key] = how;
            foreach (var o in Here) if (GorgePlace.LayerAt(o.body.y) == 6 && (!_choice.TryGetValue(o.key, out var wish) || wish != how)) return GorgeReply.Yes("yes.waitChoice");
            _choice.Clear(); State.Flag("end." + how); foreach (var o in Here) o.fed = true; Tell("end", null, p.body.At, how); NextDay(); return GorgeReply.Yes();
        }

        // Before the new day: what the other one carried up is in the chest, and a lamp brought home is hung in the window.
        private void Overnight()
        {
            if (State.Has("backstage")) State.Flag("on.moon"); if (State.Has("rung")) State.Flag("on.boat3"); var o = State.other; if (o.kept.Count > 0) { foreach (var s in o.kept) GorgeItems.Add(State.chest, s.id, s.n); o.kept.Clear(); State.Flag("doubled"); } Gone(o); _choice.Clear();
            var found = GorgeItems.Count(State.chest, Lamp) > 0; GorgeItems.Add(State.chest, Lamp, -GorgeItems.Count(State.chest, Lamp)); foreach (var p in Here) { var n = GorgeItems.Count(p.basket, Lamp); if (n < 1) continue; found = true; GorgeItems.Add(p.basket, Lamp, -n); }
            if (found && !State.Has("lamp")) { State.Flag("lamp"); Tell("end", null, default, "lamp"); }
        }

        private bool LampAway => State.Has("lamp") || GorgeItems.Count(State.chest, Lamp) > 0 || State.players.Any(p => GorgeItems.Count(p.basket, Lamp) > 0) || State.hoists.Any(h => GorgeItems.Count(h.load, Lamp) > 0);
    }
}
