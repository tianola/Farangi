using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Seven plates are laid in the square every evening, for six dark houses. The seventh is for whoever lives on
    /// the farm. Nothing says so: one brings food cooked there, puts it on the plate, and at ten sits down.
    /// Then nobody is surprised, and the empty glass fogs with a breath that can be picked up by hand.
    /// </summary>
    public static class TownTable
    {
        public const string Plate = "town.plate7", Glass = "town.glass", Seventh = "town.chair6";
        public const string Done = "town.plate.done";
        private const string Laid = "town.laid", Fog = "town.fog";
        private const float Ten = TownBreath.Ten, Until = Ten + 30f, Stays = 25f, Seat = .9f;

        public static void Build(GorgePlace p, float x, float y, float z)
        {
            var a = (25f + 6 * 360f / 7f) * MathF.PI / 180f;
            p.Put(Plate, "plate", x + MathF.Sin(a) * 1.25f, y, z + MathF.Cos(a) * 1.25f);
            p.Put(Glass, "glass", x + MathF.Sin(a + .3f) * 1.25f, y, z + MathF.Cos(a + .3f) * 1.25f);
        }

        public static GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s)
        {
            GorgeOffer O(string verb, string why = null, string item = null) => new GorgeOffer { Verb = verb, Target = s.Id, Why = why, Item = item };
            if (s.Id == Plate && !g.State.Has(Done))
            {
                if (!string.IsNullOrEmpty(g.Mark(Laid).text)) return null;
                var food = Food(p);
                return O("layPlate", food == null ? "no.town.nofood" : g.State.clock >= Ten ? "no.town.late" : null, food);
            }
            if (s.Id == Glass && Foggy(g)) return O("takeGlass");
            if (s.Kind == "chair") return O("sitTable", s.Id != Seventh ? "no.town.seat" : null);
            return null;
        }

        public static GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            if (a.verb != "layPlate" && a.verb != "takeGlass" && a.verb != "sitTable") return null;
            var s = g.Place.Spot(a.target);
            if (s == null || (p.body.At - s.At).Length > GorgeGame.Reach) return GorgeReply.No("no.far");
            var offer = Offer(g, p, s);
            if (offer == null || offer.Verb != a.verb) return GorgeReply.No("no.what");
            if (!offer.Ok) return GorgeReply.No(offer.Why);
            if (a.verb == "layPlate")
            {
                GorgeItems.Add(p.basket, offer.Item, -1);
                g.Mark(Laid).text = offer.Item; g.Changed();
                return GorgeReply.Yes("yes.town.laid");
            }
            if (a.verb == "takeGlass") { g.Set(Done); g.Mark(Fog).n = 0; g.Changed(); return GorgeReply.Yes("yes.town.breath"); }
            var b = p.body; b.x = s.At.x; b.z = s.At.z; b.yaw = s.Yaw; b.pose = 2; g.Changed();
            return GorgeReply.Yes("yes.town.sat");
        }

        public static void Step(GorgeGame g)
        {
            if (g.State.Has(Done) || string.IsNullOrEmpty(g.Mark(Laid).text)) return;
            var clock = g.State.clock; var fog = g.Mark(Fog);
            if (fog.n == 1)
            {
                if (clock - fog.f > Stays) { fog.n = 0; g.Mark(Laid).text = null; g.Changed(); }
                return;
            }
            if (clock < Ten || clock > Until) return;
            var chair = g.Place.Spot(Seventh).At;
            foreach (var p in g.State.players)
            {
                if (!p.here || p.body.pose != 2 || (p.body.At - chair).Length > Seat) continue;
                fog.n = 1; fog.f = clock; g.Sounds(chair, .5f); g.Changed();
                return;
            }
        }

        /// <summary>Whether the glass holds a breath that can be taken now.</summary>
        public static bool Foggy(GorgeGame g) => !g.State.Has(Done) && g.Mark(Fog).n == 1;

        /// <summary>By morning the plates are cleared, and tonight the table is laid again.</summary>
        public static void Dawn(GorgeGame g)
        {
            g.Mark(Laid).text = null; var fog = g.Mark(Fog); fog.n = 0; fog.f = 0f; g.Changed();
        }

        private static string Food(PlayerState p)
        {
            foreach (var stack in p.basket) if (GorgeItems.Of(stack.id)?.Kind == "food") return stack.id;
            return null;
        }
    }
}
