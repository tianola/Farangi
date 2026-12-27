using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// What gets built by hand in the town: the plank pushed across to the cafe roof, the three planks carried
    /// to the broken bridge and lashed there, and the leaking bucket that holds the brake for somebody alone.
    /// </summary>
    public static class TownWorks
    {
        public const string Slide = "town.plankslide", Knot = "town.knot", Stack = "town.planks", End = "town.bridgeend";
        public const string Bridge = "town.bridge.done", Plank = "town.plank.done", Owed = "owed.knot";
        public const int Planks = 3;
        public const float Full = 10f, Leak = .25f, Enough = 4f;
        private const float Run = 3.2f, Slosh = 1.5f;   // metres a second before water goes over the rim, and litres lost a second then
        private const string Carry = "town.carry", Laid = "town.laid.planks", Water = "town.bucket", Hung = "!brake";

        public static void Build(GorgePlace p)
        {
            p.Work(new Grip { Id = Slide, Kind = Grip.Slide, At = new P3(-18.8f, -11.9f, 1.9f), Yaw = 90f, High = 2.6f, Mass = 1.4f, Stick = .15f, Loud = .5f, Hands = 2 });
            p.Work(new Grip { Id = Knot, Kind = Grip.Rope, At = new P3(-35.6f, -22f, 7.9f), High = 1.2f, Mass = .3f, Hands = 2 });
            p.Put(Stack, "planks", -9f, -16f, 9.4f);
            p.Put(End, "bridgeend", -35.4f, -22f, 7f);
        }

        public static bool Carries(GorgeGame g, PlayerState p) => g.Mark(Carry).text == p.key;
        public static int Down(GorgeGame g) => g.Mark(Laid).n;
        public static float Litres(GorgeGame g) => g.Mark(Water).f;
        /// <summary>Whether the hung bucket is still heavy enough to keep the brake off.</summary>
        public static bool Holds(GorgeGame g) => g.Mark(Water).text == Hung && g.Mark(Water).f > Enough;

        public static GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s)
        {
            GorgeOffer O(string verb, string why = null) => new GorgeOffer { Verb = verb, Target = s.Id, Why = why };
            if (s.Id == Stack && !g.State.Has(Bridge))
                return O("takePlank", !string.IsNullOrEmpty(g.Mark(Carry).text) ? "no.town.hands" : Down(g) >= Planks ? "no.town.enough" : null);
            if (s.Id == End && !g.State.Has(Bridge) && Carries(g, p)) return O("layPlank");
            var bucket = g.Mark(Water);
            if (s.Id == "town.barrel" && !g.State.Has(TownRig.Water))
                return O("fillBucket", !string.IsNullOrEmpty(bucket.text) && bucket.text != p.key ? "no.town.taken" : null);
            if (s.Id == "town.brake" && !g.State.Has(TownRig.Water))
            {
                if (bucket.text == p.key) return O("hangBucket");
                if (bucket.text == Hung) return O("takeBucket");
            }
            return null;
        }

        public static GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            if (a.verb != "takePlank" && a.verb != "layPlank" && a.verb != "fillBucket" && a.verb != "hangBucket" && a.verb != "takeBucket") return null;
            var s = g.Place.Spot(a.target);
            if (s == null || (p.body.At - s.At).Length > GorgeGame.Reach) return GorgeReply.No("no.far");
            var offer = Offer(g, p, s);
            if (offer == null || offer.Verb != a.verb) return GorgeReply.No("no.what");
            if (!offer.Ok) return GorgeReply.No(offer.Why);
            g.Changed();
            switch (a.verb)
            {
                case "takePlank": g.Mark(Carry).text = p.key; return GorgeReply.Yes("yes.town.plank");
                case "layPlank": g.Mark(Carry).text = null; g.Mark(Laid).n++; g.Sounds(s.At, .4f); return GorgeReply.Yes("yes.town.laidplank");
                case "fillBucket": { var b = g.Mark(Water); b.text = p.key; b.f = Full; Forget(g); return GorgeReply.Yes("yes.town.bucket"); }
                case "hangBucket": g.Mark(Water).text = Hung; return GorgeReply.Yes("yes.town.hung");
                default: g.Mark(Water).text = p.key; Forget(g); return GorgeReply.Yes("yes.town.bucket");
            }
        }

        public static float Push(GorgeGame g, Grip grip)
        {
            // there is nothing to lash until all three lie across
            return grip.Id == Knot && Down(g) < Planks ? -3f : 0f;
        }

        public static void Step(GorgeGame g)
        {
            if (!g.State.Has(Plank) && g.GripOf(Slide).at >= .98f) g.Set(Plank);
            Lash(g);
            Pour(g);
        }

        // One full pull holds the planks, a second one over it is the knot that stays. Who only pulls once owes it.
        private static void Lash(GorgeGame g)
        {
            if (Down(g) < Planks) return;
            var rope = g.GripOf(Knot); var knot = g.Mark(Knot);
            if (knot.n >= 2) return;
            if (knot.text == "pulled") { if (rope.at <= .2f) { knot.text = null; g.Changed(); } return; }
            if (rope.at < .95f) return;
            knot.text = "pulled"; knot.n++;
            if (knot.n == 1) { g.Set(Bridge); g.Set(Owed); } else g.Unset(Owed);
            g.Changed();
        }

        private static void Pour(GorgeGame g)
        {
            var bucket = g.Mark(Water);
            if (string.IsNullOrEmpty(bucket.text)) return;
            if (bucket.text == Hung) { bucket.f = MathF.Max(0f, bucket.f - Leak * GorgeGame.Tick); return; }
            var p = g.Find(bucket.text);
            if (p == null || !p.here) { Dawn(g); return; }
            var last = g.Mover("town.bucket.pos", "bucketpos");
            var here = p.body.At;
            var speed = last.act == "known" ? P3.Flat(here, last.at) / GorgeGame.Tick : 0f;
            last.act = "known"; last.at = here;
            var lost = Leak;
            // a step longer than twelve metres a second is being carried somewhere, not running
            if (speed > Run && speed < 12f || p.body.mode == Mode.Air) lost += Slosh;
            bucket.f = MathF.Max(0f, bucket.f - lost * GorgeGame.Tick);
        }

        private static void Forget(GorgeGame g) => g.Mover("town.bucket.pos", "bucketpos").act = null;

        /// <summary>Overnight the bucket goes back to its barrel. Planks that lie across stay there.</summary>
        public static void Dawn(GorgeGame g)
        {
            var bucket = g.Mark(Water); bucket.text = null; bucket.f = 0f; g.Mark(Carry).text = null; g.Changed();
        }
    }
}
