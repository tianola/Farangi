using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>Something built once at the workbench. Needs: a find it is made of, or null.</summary>
    public sealed class HomeDef { public string Id, Needs; public int Cost; }

    // What makes the house better, and the closed box that somebody wants back.
    public sealed partial class GorgeGame
    {
        public static readonly HomeDef[] Works =
        {
            new HomeDef { Id = "pot", Cost = 80 }, new HomeDef { Id = "barrel", Cost = 110 }, new HomeDef { Id = "quilt", Cost = 180 },
            new HomeDef { Id = "window", Cost = 90, Needs = "paintedWindow" }, new HomeDef { Id = "frame", Cost = 160, Needs = "pulley" }, new HomeDef { Id = "coat", Cost = 240, Needs = "featherLeaf" }
        };
        public const int Barrels = 4, Frame = 4, Fine = 40; public const float HuntPace = 2.6f, HuntLead = 14f, HuntLate = 6f, HuntReach = 1.2f, HuntFar = 8f;
        private readonly List<P3> _tracks = new List<P3>();

        public bool Built(string work) => State.Has("home.", work);
        public int Room => GorgeItems.Room + (Built("frame") ? Frame : 0);
        public bool Fits(List<Stack> basket, string id, int n = 1) => GorgeItems.Fits(basket, id, n, Room);

        private GorgeReply Build(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "bench") == null) return GorgeReply.No("no.far"); var work = Works.FirstOrDefault(w => w.Id == a.item); if (work == null) return GorgeReply.No("no.what"); if (Built(work.Id)) return GorgeReply.No("no.built");
            if (work.Needs != null && Got(p, work.Needs) < 1) return GorgeReply.No("no.needs"); if (State.coins < work.Cost) return GorgeReply.No("no.coins");
            State.coins -= work.Cost; if (work.Needs != null) Spend(p, work.Needs); State.Flag("home." + work.Id); Wear(); return GorgeReply.Yes("yes.home." + work.Id);
        }

        private void Wear() { foreach (var p in State.players) { p.body.coat = Built("coat"); p.body.knots = Met(Roper) || State.Has("unpaid.gloves"); } }

        // What the house did during the night.
        private void HomeDawn()
        {
            if (Built("barrel")) foreach (var b in State.beds.Take(Barrels)) b.wet = true; if (Built("pot")) GorgeItems.Add(State.chest, GorgeItems.Coffee, Math.Max(0, Math.Max(1, Here.Count()) - GorgeItems.Count(State.chest, GorgeItems.Coffee))); Wear();
        }

        // ---- the closed box ----

        // One a day, from the second day on. It pays like an instalment and has an owner.
        private void HuntDawn()
        {
            var h = State.hunt; h.by = null; h.to = null; h.on = false; h.wait = 0f; _tracks.Clear(); if (State.day < 2) return; var from = Place.Spot("fixer").At; var houses = Place.Kind("house").ToList(); var to = houses[State.Roll(houses.Count)];
            h.to = to.Id; h.pay = 60 + (int)((P3.Flat(to.At, from) + MathF.Abs(to.At.y - from.y)) * .9f);
        }

        private GorgeReply Job(PlayerState p, string target)
        {
            if (At(p, target, "fixer") == null) return GorgeReply.No("no.far"); var h = State.hunt; if (h.to == null || h.by != null) return GorgeReply.No("no.job"); if (!Fits(p.basket, GorgeItems.Box)) return GorgeReply.No("no.heavy");
            h.by = p.key; h.on = false; h.wait = HuntLead; h.at = p.body.At; _tracks.Clear(); GorgeItems.Add(p.basket, GorgeItems.Box); return GorgeReply.Yes("yes.job");
        }

        private GorgeReply Delivered(PlayerState p) { var pay = State.hunt.pay; Drop(p); Earn(pay); State.Flag("box"); return GorgeReply.Yes("yes.box"); }

        // The job is over, one way or another; there is no second one the same day.
        private void Drop(PlayerState p) { var h = State.hunt; if (p != null) GorgeItems.Add(p.basket, GorgeItems.Box, -GorgeItems.Count(p.basket, GorgeItems.Box)); h.by = null; h.to = null; h.on = false; _tracks.Clear(); Revision++; }

        // He walks in the carrier's steps, faster than a walk and slower than a run, and only while nobody looks at him.
        // He never appears close by or in plain sight, so whoever is caught had the time to turn around.
        private void Hunt()
        {
            var h = State.hunt; if (h.by == null) return; var who = Find(h.by); if (who == null || !who.here) return; var b = who.body; if ((b.mode == Mode.Walk || b.mode == Mode.Climb) && (_tracks.Count == 0 || (_tracks[_tracks.Count - 1] - b.At).Length > .35f)) _tracks.Add(b.At);
            if (h.wait > 0f) { h.wait -= Tick; return; } if (_tracks.Count == 0) return;
            if (!h.on) { if ((_tracks[0] - b.At).Length < HuntFar || Watched(_tracks[0])) return; h.on = true; h.at = _tracks[0]; Face(h, b.At); Tell("hunted", who, h.at); return; }
            if (Watched(h.at)) return; if ((_tracks[0] - h.at).Length > 4f) { h.on = false; h.wait = HuntLate; return; } // a ride or a door: he comes after, never at once
            Follow(_tracks, ref h.at, ref h.yaw, HuntPace * (Met(Lamper) ? .8f : 1f), true); Face(h, b.At); if (b.mode != Mode.Walk || (b.At - h.at).Length > HuntReach) return;
            State.coins = Math.Max(0, State.coins - Fine); Tell("caught", who, h.at); Drop(who);
        }

        // He is flat, so he goes with his face to the carrier: whoever turns around must meet eyes, not an edge or a back.
        private static void Face(HuntState h, P3 at) { var to = at - h.at; if (to.x * to.x + to.z * to.z > .0001f) h.yaw = MathF.Atan2(to.x, to.z) * 180f / MathF.PI; }

        // Unlike a turning street he does not stop because somebody is near: with his back turned, the carrier is caught.
        private bool Watched(P3 at) { foreach (var p in State.players) if (p.here && p.body.mode != Mode.Sleep && _last.TryGetValue(p.key, out var i) && GorgeSight.Sees(p.body.At + new P3(0f, 1.5f, 0f), i.yaw, i.pitch, at + new P3(0f, 1.2f, 0f), 0f)) return true; return false; }

        // One tick along somebody's steps. A gap is a door or a ride: the double crosses it at once, whoever goes the whole way stops there and Hunt decides.
        private static void Follow(List<P3> trail, ref P3 at, ref float yaw, float pace, bool whole = false)
        {
            for (var left = pace * Tick; left > 0f && trail.Count > (whole ? 0 : 1);)
            {
                var to = trail[0] - at; var far = to.Length; if (whole && far > 4f) return; if (far > .01f) yaw = MathF.Atan2(to.x, to.z) * 180f / MathF.PI;
                if (far <= left || far > 4f) { at = trail[0]; trail.RemoveAt(0); left -= far; } else { at += new P3(to.x * left / far, to.y * left / far, to.z * left / far); left = 0f; }
            }
        }
    }
}
