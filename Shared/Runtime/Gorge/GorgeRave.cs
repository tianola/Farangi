using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>What the machine in the rock is doing. Mix: what somebody at the desk asked for, from this bar on. Hush: how long it has been kept silent, in seconds.</summary>
    [Serializable] public sealed class RaveState { public string mix; public int from; public float hush; public int waves; }

    // The level without a night. Everybody dances and nobody knows since when. People may do as they like in here; everything has its price.
    public sealed partial class GorgeGame
    {
        public const string Moon = "moonDust", Stone = "stoneMilk", Backwards = "backwards", Wax = "wax", Drums = "drums", Acid = "acid", More = "bass", Reversed = "back", Hush = "hush", Pull = "pull", Tune = "tune";
        public static readonly string[] Mixes = { More, Drums, Acid, Reversed, Hush }, Doses = { Moon, Stone, Backwards }; public static readonly string[] Episodes = { "stare", "prompt", "self", "clock", "whisper", "rewind", "move" };
        public const int MixBars = 16, Chats = 3, Raver = 7; public const float High = 150f, HushHolds = 64f, LoudFrom = 86f, Loud = .006f;
        private static readonly float[] WavesAt = { 4f, 18f, 33f, 47f };

        /// <summary>The plug has been pulled. It never starts again.</summary>
        public bool Quiet => State.Has("heart.pull");
        /// <summary>The heart under the machine beats like the player's own.</summary>
        public bool Tuned => State.Has("heart.tune");
        public bool Heard => State.Has("heart.heard");
        /// <summary>The bar the machine is in. It follows from the clock, so everybody hears the same.</summary>
        public int BarNow => (int)Math.Floor(Now / GorgeMusic.BarTime);
        /// <summary>What the desk asks for in this bar, or null when the machine plays what it likes.</summary>
        public string MixNow => State.rave.hush > 0f ? Hush : State.rave.mix != null && BarNow >= State.rave.from && BarNow < State.rave.from + MixBars ? State.rave.mix : null;

        // ---- free things ----

        private GorgeReply Pose(PlayerState p, int pose) { if (p.body.mode != Mode.Walk) return GorgeReply.No("no.hands"); p.body.pose = p.body.pose == pose ? 0 : pose; return GorgeReply.Yes(); }

        // Dancing keeps the cold of the climb away and gives breath. It also makes one forget what one is called.
        private void Party(PlayerState p)
        {
            var b = p.body; if (p.twin && !Named(Own)) b.loss[Sense.Names] = MathF.Max(b.loss[Sense.Names], .9f); if (Quiet) b.loss[Sense.Sound] = 0f; p.lit = b.raised ? p.lit + Tick : 0f;
            if (p.high != null) Trip(p); if (b.pose == 2) { b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 10f * Tick); b.strain = MathF.Max(0f, b.strain - .05f * Tick); } if (!GorgeMap.Party(b.At)) return; if (!State.Has("party")) { State.Flag("party"); RaveFinds(); Revision++; Tell("party", p, b.At); }
            if (Quiet || State.rave.hush > 0f) return; if (b.pose == 1) { b.breath = MathF.Min(GorgeWalk.MostBreath(b), b.breath + 8f * Tick); b.warm = MathF.Min(CoffeeWarm, MathF.Max(b.warm, 0f) + 6f * Tick); b.loss[Sense.Names] = MathF.Min(1f, b.loss[Sense.Names] + .0016f * Tick); }
            if (b.z > LoudFrom && b.z < 100f && b.y < -70f && GorgeItems.Count(p.basket, Wax) < 1) b.loss[Sense.Sound] = MathF.Min(1f, b.loss[Sense.Sound] + Loud * (MixNow == More ? 2f : 1f) * Tick);
        }

        // ---- the desk ----

        private GorgeReply Mix(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "desk") == null) return GorgeReply.No("no.far"); if (Quiet) return GorgeReply.No("no.quietNow"); if (!Mixes.Contains(a.item)) return GorgeReply.No("no.what"); var r = State.rave; if (r.hush > 0f) { r.hush = 0f; r.mix = null; Tell("music", p, p.body.At); return GorgeReply.Yes("yes.mix.on"); }
            if (a.item == Hush && State.foes.Any(f => f.kind == Giant)) { foreach (var f in State.foes) if (f.kind == Giant && f.step >= 0) { f.step = -9999; Do_(f, "dizzy"); Tell("dizzy", p, f.at); return GorgeReply.Yes("yes.mix.giant"); } return GorgeReply.No("no.giantHush"); }
            if (a.item == Hush) { r.mix = null; r.hush = Tick; r.waves = 0; foreach (var f in State.foes) if (f.kind == Thief || f.kind == Horn) f.act = "gone"; Tell("hush", p, p.body.At); return GorgeReply.Yes(Heard ? "yes.mix.hushAgain" : "yes.mix.hush"); }
            r.mix = a.item; r.from = BarNow + 1; Tell("mix", p, p.body.At, a.item); return GorgeReply.Yes("yes.mix." + a.item);
        }

        // Keep it silent long enough and one hears what drives it. The crew does not want that.
        private void Guard()
        {
            var r = State.rave; r.hush += Tick; if (Heard) { if (r.hush > 30f) Pressed(null); return; } var many = 0; foreach (var p in State.players) if (Fair(p)) many++;
            if (r.waves < WavesAt.Length && r.hush > WavesAt[r.waves]) { r.waves++; for (var n = 0; n < 1 + many + r.waves / 2; n++) { var f = Rouse(Hand, Shade(Place.Spot("desk").At, false), null, 3); f.at += new P3(n * .3f, 0f, 0f); if (!Ground.Stand(f.at.x, f.at.y, f.at.z, out _)) f.at = f.to; } Tell("wave", null, Place.Spot("desk").At); }
            if (r.hush < HushHolds) return; State.Flag("heart.heard"); r.hush = 0f; r.mix = null; foreach (var f in State.foes) if (f.kind == Hand && f.act != "flee") Do_(f, "leave"); Revision++; Tell("heard", null, Place.Spot("heart").At);
        }
        private void Pressed(FoeState by) { State.rave.hush = 0f; State.rave.mix = null; if (by != null) Do_(by, "leave"); Revision++; Tell("pressed", null, Place.Spot("desk").At); }

        // ---- the heart ----

        // One of the two, once, for everybody who shares the farm.
        private GorgeReply Heart(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "heart") == null) return GorgeReply.No("no.far"); if (Quiet || Tuned) return GorgeReply.No("no.heartDone"); if (a.item != Pull && a.item != Tune) return GorgeReply.No("no.what");
            State.Flag("heart." + a.item); if (a.item == Pull) { State.foes.Clear(); _rings.Clear(); State.rave = new RaveState(); } Tell("end", null, p.body.At, "heart." + a.item); return GorgeReply.Yes();
        }

        // ---- the one who hands things out ----

        // He takes nothing but food from the farm: down there nobody remembers what bread is.
        private GorgeReply Swap(PlayerState p, GorgeAct a)
        {
            if (At(p, a.target, "milkman") == null) return GorgeReply.No("no.far"); if (Quiet) return GorgeReply.No("no.quietNow"); if (!Doses.Contains(a.item)) return GorgeReply.No("no.what"); var meal = Cheapest(p); if (meal == null) return GorgeReply.No("no.milkFood");
            GorgeItems.Add(p.basket, meal, -1); if (!Fits(p.basket, a.item)) { GorgeItems.Add(p.basket, meal); return GorgeReply.No("no.heavy"); } GorgeItems.Add(p.basket, a.item); return GorgeReply.Yes("yes.milk");
        }

        // Nobody ever has to. A second one before the first is over is one too many.
        private GorgeReply Dose(PlayerState p, string item)
        {
            if (!Doses.Contains(item) || GorgeItems.Count(p.basket, item) < 1) return GorgeReply.No("no.have"); GorgeItems.Add(p.basket, item, -1); if (p.high != null) { Down(p); Down(p, item); Black(p); return GorgeReply.Yes("yes.tooMuch"); }
            p.high = item; p.left = High; p.next = 9f; if (item == Stone) p.body.breath = GorgeWalk.MostBreath(p.body); Tell("high", p, p.body.At, item); return GorgeReply.Yes("yes.high." + item);
        }

        private void Trip(PlayerState p)
        {
            var b = p.body; p.left -= Tick; if (p.high == Stone) b.breath = GorgeWalk.MostBreath(b); if (p.left <= 0f) { var what = p.high; Down(p); Tell("sober", p, b.At, what); Revision++; return; } p.next -= Tick; if (p.next > 0f) return; p.next = 15f + State.Roll(12);
            if (p.high == Moon && State.Roll(2) == 0 && b.mode == Mode.Walk && State.foes.Count < 8 && GorgeMap.Party(b.At)) { var ghost = Rouse(Thief, Shade(b.At, true), p.key, 1); ghost.ghost = true; return; }
            var pick = Episodes[State.Roll(Episodes.Length)]; if (pick == "move") { if (b.mode == Mode.Walk && GorgeMap.Party(b.At) && State.rave.hush <= 0f) Black(p); else pick = "whisper"; } if (pick != "move") Tell("episode", p, b.At, pick);
        }

        // What it cost is seen when it is over, and once more the next morning.
        private void Down(PlayerState p, string item = null) { var what = item ?? p.high; var sense = what == Moon ? Sense.Colour : what == Stone ? Sense.Breath : Sense.Names; p.body.loss[sense] = MathF.Min(1f, p.body.loss[sense] + (what == Stone ? .6f : .4f)); p.body.breath = MathF.Min(p.body.breath, GorgeWalk.MostBreath(p.body)); p.high = null; p.left = 0f; p.after = true; }

        // They come to themselves somewhere else, dancing.
        private void Black(PlayerState p)
        {
            var b = p.body; if (!GorgeMap.Party(b.At) || b.mode != Mode.Walk) { b.dazed = 1.5f; Tell("black", p, b.At); return; } var spots = GorgeMap.Crowd; var i = State.Roll(spots.Length); if ((spots[i] - b.At).Length < 8f) i = (i + 1) % spots.Length; Tell("black", p, b.At); b.At = spots[i]; b.yaw = State.Roll(360); b.pose = 1; b.dazed = 1.5f; p.holding = null; p.safe = MathF.Max(p.safe, 5f);
        }

        // ---- talk ----

        private GorgeReply Chat(PlayerState p, string target)
        {
            if (At(p, target, "raver") is not { } s) return GorgeReply.No("no.far"); if (Quiet) return GorgeReply.Yes("rave." + s.Data + ".quiet"); var n = 0; while (n < Chats - 1 && p.read.Contains("rave." + s.Data + "." + n)) n++; if (!p.read.Contains("rave." + s.Data + "." + n)) p.read.Add("rave." + s.Data + "." + n); return GorgeReply.Yes("rave." + s.Data + "." + n);
        }

        // ---- the night, and the morning after ----

        // Two in the morning means nothing in there. Whoever is still inside wakes in a tent and keeps what they carry.
        private bool Stays(PlayerState p) { if (Quiet || !GorgeMap.Party(p.body.At) || p.body.mode == Mode.Climb || p.body.mode == Mode.Ride) return false; p.camp = "tent1"; p.after = true; Tell("allNight", p, p.body.At); return true; }

        private void RaveNight()
        {
            State.foes.Clear(); _rings.Clear(); State.rave.hush = 0f; State.rave.mix = null; foreach (var p in State.players)
            {
                p.high = null; p.left = 0f; if (p.after) { p.after = false; foreach (var sense in new[] { Sense.Colour, Sense.Names }) p.body.loss[sense] = MathF.Max(p.body.loss[sense], .25f); State.Flag("after"); if (p.here) Tell("after", p, p.body.At); } if (Tuned && !Named(Own)) p.body.loss[Sense.Names] = MathF.Max(p.body.loss[Sense.Names], .2f);
                // Whoever wears the face goes up at night. It waters the beds better than they do, and it takes its wages.
                if (p.twin) { foreach (var b in State.beds) if (b.crop != null) b.wet = true; State.coins -= Math.Min(State.coins, 20); State.Flag("twin.farm"); if (p.here) Tell("twinFarm", p, p.body.At); }
            }
        }
        private void Camp(PlayerState p) { if (p.camp != null && Place.Spot(p.camp) is { } tent) { Free(p.body); p.body.At = tent.At; p.body.yaw = tent.Yaw; p.holding = null; } else if (Refuge(p.rest) is { } own) { Free(p.body); p.body.At = own.At; p.body.even = own.At.y; p.body.yaw = own.Yaw; p.holding = null; } else Home(p); p.camp = null; }

        // The things people lose while they dance. Nothing is drawn from the dice before somebody has been there, so other farms go on as they were.
        private void RaveFinds()
        {
            if (!State.Has("party")) return; State.finds.RemoveAll(f => Place.Spot(f.spot)?.Layer == Raver); var spots = Place.Kind("find").Where(s => s.Layer == Raver).ToList(); var kinds = GorgeItems.Finds(Raver); for (var n = Math.Min(5, spots.Count); n > 0; n--) { var i = State.Roll(spots.Count); State.finds.Add(new FindState { spot = spots[i].Id, item = kinds[State.Roll(kinds.Length)].Id }); spots.RemoveAt(i); }
        }
    }
}
