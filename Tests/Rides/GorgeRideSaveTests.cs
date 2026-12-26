using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeRideSaveTests
{
    static GorgeGame Reload(GorgeState state) => new(GorgeJson.One.Read<GorgeState>(GorgeJson.One.Write(state)));

    [Fact]
    public void Fresh_boats_are_tied_off_the_boards_with_the_bow_out()
    {
        var g = Reload(GorgeGame.Fresh(7)); Assert.Equal(new[] { "boat1", "boat2", "boat4" }, g.State.rides.Select(r => r.id).Order()); Assert.Null(g.RideOf("boat3"));
        foreach (var ride in g.State.rides) foreach (var stop in new[] { 0, 1 })
        {
            var car = g.Place.Car(ride.id); Assert.Equal(0, ride.dock); var at = GorgeRides.Dock(car, stop); Assert.Equal(1.5f, P3.Flat(car.Stops[stop], at), 4); Assert.True(g.Ground.Stand(car.Stops[stop].x, car.Stops[stop].y, car.Stops[stop].z, out _));
            foreach (var d in g.Place.Decks.Where(d => d.Look == "jetty")) { var (x, z) = d.Local(at.x, at.z); Assert.True(MathF.Abs(x) > d.HalfX + .4f || MathF.Abs(z) > d.HalfZ + .4f, ride.id + " lies on the planks at " + stop); }
        }
    }

    [Theory, InlineData(.3f, 0), InlineData(.8f, 1)]
    public void A_farm_from_before_the_oars_puts_its_passenger_on_the_nearest_jetty(float along, int nearest)
    {
        var game = Alone(); var car = game.Place.Car("boat1"); var c = game.State.cars.Single(x => x.id == car.Id); c.at = along; c.to = 1; var b = Me(game).body; b.mode = Mode.Ride; b.on = car.Id; var at = P3.Between(car.Stops[0], car.Stops[1], along); b.At = at; game.State.rides = null!; game.State.version = 1;
        var g = Reload(game.State); Assert.Equal(GorgeState.Current, g.State.version); Assert.Equal(-1, g.RideOf(car.Id).dock); Assert.True((at - g.RideOf(car.Id).boat.at).Length < .01f); Assert.Equal(Mode.Walk, Me(g).body.mode); Assert.Equal(car.Stops[nearest], Me(g).body.At);
    }

    [Fact]
    public void A_crossing_goes_on_where_it_was_saved_and_a_boat_that_somebody_leaves_drifts()
    {
        var g = Alone(); g.Join("b", "B"); var car = g.Place.Car("boat2"); foreach (var p in g.Here.ToArray()) { p.body.At = car.Stops[0]; Assert.True(g.Do(p.key, new GorgeAct { verb = "board", target = car.Id }).Ok); } Assert.True(Do(g, "castOff").Ok);
        var ride = g.RideOf(car.Id); ride.boat.at = P3.Between(car.Stops[0], car.Stops[1], .7f); ride.boat.velocity = new P3(1f, 0f, -.3f); ride.boat.roll = .17f; ride.boat.turn = -.5f; ride.boat.water = 8f;
        var before = GorgeJson.One.Write(ride); var loaded = Reload(g.State); Assert.Equal(before, GorgeJson.One.Write(loaded.RideOf(car.Id))); foreach (var key in new[] { "a", "b" }) { Assert.True(loaded.Join(key, key).Ok); Assert.Equal(Mode.Ride, Me(loaded, key).body.mode); }
        loaded.Step(); Assert.Equal(2, loaded.RideOf(car.Id).boat.people); Assert.False(Do(loaded, "leave").Ok); loaded.Leave("a"); Assert.Equal(Mode.Walk, Me(loaded).body.mode); Assert.Equal(car.Stops[1], Me(loaded).body.At); loaded.Step(); Assert.Equal(1, loaded.RideOf(car.Id).boat.people); Assert.Equal(-1, loaded.RideOf(car.Id).dock);
    }
}
