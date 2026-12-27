using System.Collections.Generic;
using static StorybookFarm.Gorge.GorgeMap;

namespace StorybookFarm.Gorge
{
    /// <summary>Behind the picture, where the sky is hung up and the streets are turned.</summary>
    public sealed class StageLevel : GorgeLevel
    {
        public override string Id => "stage";
        public override int Layer => 4;

        // The first lift hangs over a wheel with a weight at the other end. The empty one is lighter than the weight with a sandbag on it and heavier than the weight alone,
        // so a bag brings it up and carries most of whoever goes down in it. Without the bag they hold the rope or fall, and on the way up they pull all of themselves.
        public const string Lift = "lift1", Line = "lift1.rope", Bare = "lift1.bare"; // Bare: no bag hangs on the weight
        private const float Cabin = .4f, Person = .55f, Bag = .65f;
        public override float Push(GorgeGame g, Grip grip, GripState now)
        {
            if (grip.Id != Line) return 0f; var weight = Cabin - (g.State.Has(Bare) ? 0f : Bag); foreach (var p in g.State.players) if (p.here && (p.body.mode == Mode.Ride && p.body.on == Lift || p.body.mode == Mode.Grip && p.body.on == Line)) weight += Person + GorgeItems.Weight(p.basket) / 90f; return -weight;
        }

        // The weight is up when the lift is down, and only then a bag can be hung on it. The line that lets the bag go can be reached from both floors.
        public override GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s)
        {
            if (s.Kind != "sandbag" || s.Data != Lift) return null; if (!g.State.Has(Bare)) return new GorgeOffer { Verb = "unbag", Target = s.Id }; return s.Id == "bags" ? new GorgeOffer { Verb = "bag", Target = s.Id, Why = g.Turned(Line) > .03f ? "no.weightAway" : null } : null;
        }
        public override GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a)
        {
            if (a.verb != "bag" && a.verb != "unbag") return null; if (p.body.mode != Mode.Walk || g.Place.Spot(a.target) is not { Kind: "sandbag" } s || (s.At - p.body.At).Length > GorgeGame.Reach) return GorgeReply.No("no.far");
            var offer = Offer(g, p, s); if (offer?.Verb != a.verb) return GorgeReply.No("no.what"); if (!offer.Ok) return GorgeReply.No(offer.Why); if (a.verb == "bag") g.Unset(Bare); else { g.State.Flag(Bare); g.Changed(); } g.Sounds(s.At, .7f, p); return GorgeReply.Yes();
        }
        public override void Words(IDictionary<string, string> text) { text["do.bag"] = "Κρέμασε ένα σακί στο αντίβαρο"; text["do.unbag"] = "Λύσε το σακί από το αντίβαρο"; text["no.weightAway"] = "Το αντίβαρο είναι κάτω."; }

        // Behind the picture, to -150: catwalks, lifts, sandbags, and the moon on its wires.
        public override void Map(GorgePlace p)
        {
            p.Rope("ladderG1", new P3(8f, -124f, 9.8f), new P3(8f, -110f, 10.6f), "ladder"); p.Flat("fly1", 2f, 4f, 14f, 14f, -124f, "grid"); p.Run("walk1", new P3(2.3f, -124f, 8.7f), new P3(-10.3f, -130f, 19.3f), 1.5f, "catwalk"); p.Flat("fly2", -20f, 16f, -10f, 26f, -130f, "grid");
            p.Carry(Lift, "lift", 1.6f, false, new P3(-13f, -140f, 27.6f), new P3(-13f, -130f, 25.2f)); p.Car(Lift).Grip = Line; p.Work(new Grip { Id = Line, Kind = Grip.Rope, On = Lift, At = new P3(0f, 0f, -.15f), High = 10.28f, Mass = 2f, Rub = .2f, Loud = 2.2f }); p.Put("bags", "sandbag", -15.6f, -130f, 24.4f, null, Lift); p.Put("bagLine", "sandbag", -15.2f, -140f, 28.4f, null, Lift); p.Flat("loft", -16f, 26.8f, 2f, 37f, -140f, "grid"); p.Run("stairs8", new P3(2f, -140f, 33f), new P3(14f, -148f, 33f), 1.8f); p.Flat("workshop", 14f, 26f, 28f, 38f, -148f, "grid");
            p.Run("walk2", new P3(14f, -148f, 28f), new P3(-14f, -150f, 19f), 1.5f, "catwalk"); p.Flat("fly3", -30f, 14f, -14f, 24f, -150f, "grid");
            p.Solid(4.2f, -124f, 12.4f, .8f, .6f, 20f, "crate", 1.2f); p.Solid(-18.6f, -130f, 17.4f, .7f, .7f, 0f, "crate", 1.3f); p.Solid(-6f, -140f, 35.6f, 2.4f, .5f, 0f, "crate", 1.8f); p.Solid(26f, -148f, 36.4f, 1.2f, .8f, 0f, "crate", 1.6f); p.Solid(21f, -148f, 32f, 1.6f, .7f, 0f, "bench", 1f); p.Solid(-28.8f, -150f, 15.4f, .7f, .7f, 0f, "crate", 1.3f);
            p.Carry("car4", "lift", 4f, true, new P3(-24f, -86f, 16.3f), new P3(-24f, -150f, 18.4f)); p.Drum("car4", .45f, 2.6f); p.Water("car4", new P3(-25.6f, -86f, 15.6f), 0f, new P3(-22.4f, -150f, 18.6f), 0f); p.Put("lever4", "lever", -26.6f, -150f, 19.6f, null, "car4"); p.Put("leverMoon", "lever", -18.6f, -150f, 22.4f, null, "moon"); // until this level has its own way to bring the moon down
            p.Put("script", "notes", 21f, -148f, 30.6f); p.Put("hoist5", "hoist", -16.8f, -150f, 15.6f); p.Put("phone4", "phone", -29f, -150f, 22.6f);
            Finds(p, 4, new P3(13f, -124f, 5f), new P3(3f, -124f, 5f), new P3(-19f, -130f, 25f), new P3(-15f, -140f, 36f), new P3(1f, -140f, 28f), new P3(-9f, -140f, 34f), new P3(27f, -148f, 27f), new P3(15f, -148f, 37f), new P3(23.6f, -148f, 36.6f), new P3(-20f, -150f, 15f));
            p.Paper("paper6", new P3(-3f, -140f, 30f), new P3(-7f, -140f, 32f), new P3(-12f, -140f, 34f), new P3(0f, -140f, 35f)); p.Paper("paper7", new P3(17f, -148f, 35f), new P3(24f, -148f, 29f), new P3(18f, -148f, 31f));
        }

        public override IEnumerable<StoryBeat> Beats => new[]
        {
            new StoryBeat { Id = "script", At = "script", Layer = 4 },
            new StoryBeat { Id = "script2", At = "script", Layer = 4, After = "script" },
            new StoryBeat { Id = "stage", At = "phone4", Layer = 4 }
        };
    }
}
