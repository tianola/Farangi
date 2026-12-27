using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The tall lifts work with water: a tank under the cabin, another on the weight at the far end of the same cable, and one spring above. A lever at either station opens it, and it fills whichever tank is up there.
    /// A tank that comes down lets its water go by itself. So water always pulls towards the station below: the cabin's own takes it down, the other one brings it up.
    /// </summary>
    public static class GorgeTank
    {
        public const float Full = 2.4f, Fill = .42f, Drain = 1.1f, Counter = .55f, Press = 4.6f, Fast = 5f; // in hands, and in hands a second. The weight is as heavy as the cabin and one person. Faster than Fast a flywheel brakes too
        public static string Own(string car) => car + ".tank"; public static string Far(string car) => car + ".poise"; public static string Valve(string car, int stop) => car + ".valve" + stop;

        /// <summary>Gives a lift with a drum its water. The first stop is the upper one.</summary>
        public static void Water(this GorgePlace p, string id, P3 above, float yawAbove, P3 below, float yawBelow)
        {
            var line = p.Grip(GorgeCabin.Line(id)); line.Weight = Counter; line.Rub = .18f; line.Press = Press;
            foreach (var tank in new[] { Own(id), Far(id) }) p.Work(new Grip { Id = tank, Kind = Grip.Lever, On = id, High = Full, Mass = 1f, Hands = 0, Loud = 99f });
            for (var i = 0; i < 2; i++) p.Work(new Grip { Id = Valve(id, i), Kind = Grip.Lever, Feeds = id, At = i == 0 ? above : below, Yaw = i == 0 ? yawAbove : yawBelow, High = .7f, Load = .5f, Mass = .08f, Rub = .3f, Stick = .02f, Loud = 9f });
        }

        /// <summary>How much more water it takes to travel without the crank, for a load that is about to step in. Way 1 is down.</summary>
        public static float Wants(GorgeGame g, string car, int way, float load) { var line = g.Place.Grip(GorgeCabin.Line(car)); return Math.Clamp(line.Rub * GorgeCabin.Calm + .2f - (g.Hangs(line) + load) * way, 0f, Full - g.GripOf(way > 0 ? Own(car) : Far(car)).at); }
    }

    public sealed partial class GorgeGame
    {
        // The spring is above, so only the tank that is up there fills, and the one below empties.
        private void Waters()
        {
            foreach (var car in Place.Cars)
            {
                if (Place.Grip(GorgeTank.Own(car.Id)) == null) continue; var own = GripOf(GorgeTank.Own(car.Id)); var far = GripOf(GorgeTank.Far(car.Id)); var at = Turned(car.Grip); if (at > .001f && at < .999f) continue;
                var (up, down) = at < .5f ? (own, far) : (far, own); var open = MathF.Max(Turned(GorgeTank.Valve(car.Id, 0)), Turned(GorgeTank.Valve(car.Id, 1))); if (open < .08f) open = 0f; var was = up.at; up.at = MathF.Min(GorgeTank.Full, up.at + GorgeTank.Fill * open * Tick); down.at = MathF.Max(0f, down.at - GorgeTank.Drain * Tick);
                if (was < GorgeTank.Full && up.at >= GorgeTank.Full) Tell("tankFull", null, car.Stops[0], car.Id);
            }
        }
    }
}
