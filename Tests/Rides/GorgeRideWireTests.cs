using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

public sealed class GorgeRideWireTests
{
    [Fact]
    public void A_rolling_hull_keeps_its_position_and_driver_across_a_snapshot()
    {
        var host = new GorgeGame(GorgeGame.Fresh(5));
        host.Join("rower", "Rower");
        var rider = host.Find("rower")!;
        var ride = host.RideOf("boat1")!;
        ride.dock = -1;
        ride.boat.at = new P3(-8f, -168f, 27f);
        ride.boat.yaw = 1.25f;
        ride.boat.roll = .18f;
        ride.boat.velocity = new P3(.5f, 0f, .8f);
        rider.body.mode = Mode.Grip;
        rider.body.on = "boat1.oarR";
        rider.body.At = ride.boat.at;

        var moves = GorgeMoves.Of(host, 7);
        var json = GorgeJson.One;
        var guest = new GorgeGuest(json, _ => { });
        guest.Heard("w" + json.Write(new GorgeWelcome { me = "rower", most = 4 }));
        guest.Heard("s" + json.Write(new GorgeWhole { here = { "rower" }, tick = 7, state = host.State }));
        guest.Heard("m" + json.Write(moves));

        var shown = guest.Game.RideOf("boat1")!;
        Assert.Equal(-1, shown.dock);
        Assert.Equal(ride.boat.at, shown.boat.at);
        Assert.Equal(ride.boat.velocity, shown.boat.velocity);
        Assert.Equal(ride.boat.roll, shown.boat.roll);
        Assert.Equal("boat1.oarR", guest.Game.Find("rower")!.body.on);
        Assert.NotSame(ride.boat, moves.rides.Find(x => x.id == "boat1")!.boat);
    }

    [Theory, InlineData(2), InlineData(6)]
    public void Two_friends_row_over_a_slow_line_and_both_see_one_boat(int late)
    {
        var folder = Path.Combine(Path.GetTempPath(), "gorge-" + Guid.NewGuid().ToString("N")); var state = GorgeGame.Fresh(5);
        try
        {
            var table = new GorgeTable("ABCDEFGH", state, new GorgeSave(Path.Combine(folder, "ABCDEFGH.json"), s => GorgeJson.One.Write(s), t => GorgeJson.One.Read<GorgeState>(t))); var g = table.Game; g.State.Flag("on.moon");
            var a = new Slow(table, "a", late); var b = new Slow(table, "b", late); var now = 0; var dock = g.Place.Car("boat1").Stops[0]; foreach (var k in new[] { "a", "b" }) g.Find(k)!.body.At = dock;
            void Run(int ticks, Func<int, GorgeInput> hand) { for (var i = 0; i < ticks; i++, now++) { table.Step(); a.Step(now, hand(i)); b.Step(now, hand(i)); } }
            void Ask(Slow who, string verb, string target) { GorgeReply? said = null; who.Guest.Do(new GorgeAct { verb = verb, target = target }, r => said = r); Run(2 * late + 6, _ => new GorgeInput { hy = .8f, loosed = true }); Assert.True(said?.Ok, verb + " " + said?.Key); }
            Run(10, _ => default); Ask(a, "board", "boat1"); Ask(b, "board", "boat1"); Ask(a, "castOff", "boat1"); Ask(a, "grip", "boat1.oarR"); Ask(b, "grip", "boat1.oarL");
            var from = g.RideOf("boat1")!.boat.at; var last = a.Guest.Game.RideOf("boat1")!.Shown(); float jump = 0f, apart = 0f;
            Run(180, i => { var at = a.Guest.Game.RideOf("boat1")!.Shown(); jump = MathF.Max(jump, P3.Flat(at, last)); last = at; apart = MathF.Max(apart, P3.Flat(at, a.Guest.Game.Find("b")!.body.At)); var down = i % 30 < 15; return new GorgeInput { hy = down ? .8f - i % 15 * .1f : -.7f + i % 15 * .1f, loosed = !down }; });
            var hull = g.RideOf("boat1")!.boat; Assert.True(P3.Flat(hull.at, from) > 3f, "they came only " + P3.Flat(hull.at, from) + " m"); Assert.True(jump < .15f, $"the boat jumped {jump} m on the rower's screen");
            Assert.True(apart < .4f, $"the friend sits {apart} m from the middle"); foreach (var who in new[] { a, b }) Assert.True(P3.Flat(who.Guest.Game.RideOf("boat1")!.boat.at, hull.at) < .8f, "the pictures differ");
            Run(90, _ => new GorgeInput { hy = .8f, loosed = true }); foreach (var who in new[] { a, b }) Assert.True(P3.Flat(who.Guest.Game.RideOf("boat1")!.boat.at, hull.at) < .4f);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Theory, InlineData(2), InlineData(6)]
    public void A_cabin_driven_over_a_slow_line_does_not_jump_under_whoever_drives_it(int late)
    {
        var folder = Path.Combine(Path.GetTempPath(), "gorge-" + Guid.NewGuid().ToString("N")); var state = GorgeGame.Fresh(5);
        try
        {
            var table = new GorgeTable("ABCDEFGH", state, new GorgeSave(Path.Combine(folder, "ABCDEFGH.json"), s => GorgeJson.One.Write(s), t => GorgeJson.One.Read<GorgeState>(t))); var g = table.Game;
            var a = new Slow(table, "a", late); var b = new Slow(table, "b", late); var now = 0; var car = g.Place.Car("car1"); foreach (var k in new[] { "a", "b" }) g.Find(k)!.body.At = car.Stops[0];
            void Run(int ticks, Func<GorgeInput> hand) { for (var i = 0; i < ticks; i++, now++) { g.State.foes.Clear(); g.State.clock = 500f; table.Step(); a.Step(now, hand()); b.Step(now, default); } }
            void Ask(Slow who, string verb, string target) { GorgeReply? said = null; who.Guest.Do(new GorgeAct { verb = verb, target = target }, r => said = r); Run(2 * late + 6, () => default); Assert.True(said?.Ok, verb + " " + said?.Key); }
            Run(10, () => default); Ask(a, "ride", "car1"); Ask(b, "ride", "car1"); Ask(a, "grip", GorgeCabin.Crank("car1"));
            foreach (var stop in new[] { 1, 0 })
            {
                GorgeInput Hands() { var i = new GorgeInput(); var me = a.Guest.Game.Find("a")!.body; if (me.mode == Mode.Grip) GorgeCabin.Drive(a.Guest.Game, me, stop == 0 ? -1 : 1, ref i); return i; }
                P3 Seen(Slow who) => who.Guest.Game.CarAt(who.Guest.Game.State.cars.Find(c => c.id == "car1")!); var last = Seen(a); float jump = 0f, apart = 0f, back = 0f; var began = now;
                while (now - began < 1200 && g.State.cars.Find(c => c.id == "car1")!.at != stop) { Run(1, Hands); var at = Seen(a); jump = MathF.Max(jump, (at - last).Length); back = MathF.Max(back, stop == 1 ? at.y - last.y : last.y - at.y); last = at; apart = MathF.Max(apart, (Seen(b) - b.Guest.Game.Find("b")!.body.At).Length); }
                Assert.True(g.State.cars.Find(c => c.id == "car1")!.at == stop, $"at {g.State.cars.Find(c => c.id == "car1")!.at} for {stop}"); Console.WriteLine($"P late {late} to {stop}: {(now - began) * GorgeGame.Tick:0.0} s, longest step {jump:0.000} m, back {back:0.000} m, friend {apart:0.00} m from the cabin, corrected {a.Guest.Corrections} times, at most {a.Guest.Corrected:0.000} m, {a.Guest.Farthest}");
                Assert.True(jump < .2f, $"the cabin jumped {jump} m"); Assert.True(back < .03f, $"it went back {back} m"); Run(2 * late + 6, () => default); foreach (var who in new[] { a, b }) Assert.True((Seen(who) - car.Stops[stop]).Length < .05f, "the pictures differ"); a.Guest.Game.Find("a")!.body.breath = g.Find("a")!.body.breath = 100f;
            }
            Assert.True(a.Guest.Corrected < .15f, $"corrected {a.Guest.Corrected} m");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    // A guest whose words and pictures arrive some ticks late.
    private sealed class Slow
    {
        public readonly GorgeGuest Guest; private readonly Queue<(int, string)> _up = new(), _down = new(); private readonly GorgeTable _table; private readonly string _key; private int _now;
        public Slow(GorgeTable table, string key, int late) { _table = table; _key = key; Guest = new GorgeGuest(GorgeJson.One, f => _up.Enqueue((_now + late, f))); Assert.Null(table.Sit(key, key, f => _down.Enqueue((_now + late, f)), _ => { })); }
        public void Step(int now, GorgeInput input)
        {
            _now = now; while (_down.Count > 0 && _down.Peek().Item1 <= now) Guest.Heard(_down.Dequeue().Item2); Guest.Step(input);
            while (_up.Count > 0 && _up.Peek().Item1 <= now) { var f = _up.Dequeue().Item2; if (f[0] == 'i') _table.Input(_key, GorgeJson.One.Read<GorgeInput>(f[1..])); else _table.Ask(_key, GorgeJson.One.Read<GorgeAsk>(f[1..])); }
        }
    }
}
