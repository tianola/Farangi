using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The three counterweights of the hatch. Each is let go by hand: a wedged pin at the mast, a pin that only
    /// moves while the winch brake is held off, and the glass of breath from the dark houses.
    /// </summary>
    public static class TownRig
    {
        public const string Pin = "town.pin", Brake = "town.brake", BrakePin = "town.brakepin";
        public const string Roof = "town.weight.roof", Water = "town.weight.water", Breath = "town.weight.breath";
        private const float Wedge = 3f;            // more than two hands can pull
        private const float Held = .7f, Looser = 6; // how far the brake rope must be down, and how many turns of the pin

        public static void Build(GorgePlace p)
        {
            p.Work(new Grip { Id = Pin, Kind = Grip.Slide, At = new P3(-6f, -11.9f, 1.2f), Mass = .4f, Stick = .1f, Hands = 1 });
            p.Work(new Grip { Id = Brake, Kind = Grip.Rope, At = new P3(-28f, -34f, 6.2f), High = 2.8f, Load = .8f, Mass = .6f });
            p.Flat("brakeledge", -30f, .2f, -26f, 3.4f, -30.6f, "planks");
            p.Rope("brakeladder", new P3(-26.6f, -34f, 4f), new P3(-26.6f, -30.6f, 2.8f), "ladder");
            p.Work(new Grip { Id = BrakePin, Kind = Grip.Lever, At = new P3(-28.6f, -30.6f, 2f), Mass = .4f, Stick = .1f, Hands = 1 });
        }

        public static float Push(GorgeGame g, Grip grip, GripState now)
        {
            if (grip.Id == Pin && !g.State.Has(Roof) && g.Mark(Pin).n < Looser && now.at > .3f) return -Wedge;
            if (grip.Id == BrakePin && !g.State.Has(Water) && g.Turned(Brake) < Held && !TownWorks.Holds(g) && now.at > .08f) return -Wedge;
            return 0f;
        }

        public static void Step(GorgeGame g)
        {
            var pin = g.GripOf(Pin); var mark = g.Mark(Pin);
            // one turn each time it goes from one side of its play to the other
            if (mark.n < Looser && (mark.text == "out" ? pin.at <= .08f : pin.at >= .22f)) { mark.text = mark.text == "out" ? "in" : "out"; mark.n++; g.Changed(); }
            if (pin.at >= .98f) g.Set(Roof);
            if (g.GripOf(BrakePin).at >= .98f) g.Set(Water);

            var free = (g.State.Has(Roof) ? 1 : 0) + (g.State.Has(Water) ? 1 : 0) + (g.State.Has(Breath) ? 1 : 0);
            var told = g.Mark("town.hatch");
            if (free <= told.n) return;
            told.n = free; g.Changed();
            var at = new P3(-3f, -34f, 6.2f);
            g.Sounds(at, free == 1 ? .5f : 1f);
            if (free == 3) g.Set("town.hatch.done");
        }
    }
}
