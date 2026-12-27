using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The hoists that carry finds up to the farm. Nothing pushes them but a weight that somebody pulled up by its rope: it sinks while the basket travels, and the higher it hung, the sooner the basket is there. A pawl keeps what was pulled.
    /// </summary>
    public static class GorgeHoist
    {
        public const float Way = 5.6f, Least = .3f;     // metres of rope from the floor to the top, and the share of them without which no basket moves
        private const float Beside = 1.5f;
        public static string Rope(string hoist) => hoist + ".rope";

        /// <summary>Seconds to the farm. A weight pulled up two thirds of the way is as quick as the hoists always were.</summary>
        public static float Whole(float height, float pulled) => (10f - height / 1.2f) * (1.7f - 1.1f * Math.Clamp(pulled, 0f, 1f));

        internal static void Weights(this GorgePlace p)
        {
            foreach (var s in p.Spots.ToArray()) if (s.Kind == "hoist") p.Work(new Grip { Id = Rope(s.Id), Kind = Grip.Rope, Level = s.Level, At = s.At + new P3(s.Id == "hoist2" ? -Beside : Beside, 0f, 0f), High = Way, Mass = .5f, Rub = .25f, Stick = .05f, Load = .5f, Catches = true, Hands = 2, Loud = 2.4f });
        }
    }

    public sealed partial class GorgeGame
    {
        // Whether this rope has its weight on the way: then there is nothing to pull.
        private bool Sinks(Grip g) { if (g.Kind != Grip.Rope || g.On != null) return false; foreach (var h in State.hoists) if (h.left > 0f && GorgeHoist.Rope(h.id) == g.Id) return true; return false; }

        private GorgeReply Send(HoistState h)
        {
            if (h.load.Count == 0) return GorgeReply.No("no.hoistEmpty"); var rope = GorgeHoist.Rope(h.id); h.pulled = Turned(rope); if (h.pulled < GorgeHoist.Least) return GorgeReply.No("no.hoistWeight");
            foreach (var p in State.players) if (p.body.mode == Mode.Grip && p.body.on == rope) LetGo(p); h.taken = State.Chance() < Risk(h.id); h.whole = h.left = GorgeHoist.Whole(Place.Spot(h.id).At.y, h.pulled); return GorgeReply.Yes("yes.sent");
        }

        private void Sink(HoistState h) { var s = GripOf(GorgeHoist.Rope(h.id)); s.speed = 0f; if (h.whole > 0f) s.at = GorgeHoist.Way * h.pulled * Math.Clamp(h.left / h.whole, 0f, 1f); }
    }
}
