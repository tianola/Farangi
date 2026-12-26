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
    public void Fresh_boats_are_placed_off_the_boards_once()
    {
        var g = Reload(GorgeGame.Fresh(7));
        Assert.Equal(new[] { "boat1", "boat2", "boat4" }, g.State.rides.Select(r => r.id).Order());
        foreach (var ride in g.State.rides)
        {
            var car = g.Place.Car(ride.id);
            Assert.False(ride.manual);
            Assert.Equal(0, ride.dock);
            Assert.Equal(1.5f, P3.Flat(car.Stops[0], ride.boat.at), 4);
        }
        Assert.Null(g.RideOf("boat3"));
    }

    [Theory]
    [InlineData(.3f, 0)]
    [InlineData(.8f, 1)]
    public void Old_passenger_steps_onto_nearest_jetty_and_old_vessel_keeps_its_position(float distance, int nearest)
    {
        var game = Alone();
        var car = game.Place.Car("boat1");
        var c = game.State.cars.Single(x => x.id == car.Id);
        c.at = distance;
        c.to = 1;
        var body = Me(game).body;
        body.mode = Mode.Ride;
        body.on = car.Id;
        body.At = game.CarAt(c);
        game.State.rides = null!;
        game.State.version = 1;
        var g = Reload(game.State);
        Assert.Equal(GorgeState.Current, g.State.version);
        Assert.Equal(body.At, g.RideOf(car.Id).boat.at);
        Assert.Equal(Mode.Walk, Me(g).body.mode);
        Assert.Equal(car.Stops[nearest], Me(g).body.At);
    }

    [Fact]
    public void Manual_crossing_keeps_hull_and_both_passengers_through_a_save()
    {
        var g = Alone();
        g.Join("b", "B");
        var car = g.Place.Car("boat2");
        foreach (var p in g.Here)
        {
            p.body.At = car.Stops[0];
            Assert.True(g.BoardBoat(p, car, 0));
        }
        var ride = g.RideOf(car.Id);
        ride.dock = -1;
        ride.boat.at = P3.Between(car.Stops[0], car.Stops[1], .7f);
        ride.boat.velocity = new P3(1f, 0f, -.3f);
        ride.boat.roll = .17f;
        ride.boat.turn = -.5f;
        ride.boat.water = 8f;
        foreach (var p in g.Here) p.body.At = ride.boat.at;
        var before = GorgeJson.One.Write(ride);
        var loaded = Reload(g.State);
        Assert.Equal(before, GorgeJson.One.Write(loaded.RideOf(car.Id)));
        foreach (var key in new[] { "a", "b" })
        {
            Assert.True(loaded.Join(key, key).Ok);
            Assert.Equal(Mode.Ride, Me(loaded, key).body.mode);
            Assert.Equal(ride.boat.at, Me(loaded, key).body.At);
        }
        Assert.False(Do(loaded, "stepOff").Ok);
        loaded.Leave("a");
        Assert.Equal(car.Stops[1], Me(loaded).body.At);
        Assert.Equal(1, loaded.RideOf(car.Id).boat.people);
        Assert.Equal(-1, loaded.RideOf(car.Id).dock);
        loaded.Leave("b");
        Assert.Equal(1, loaded.RideOf(car.Id).dock);
        Assert.Equal(0, loaded.RideOf(car.Id).boat.people);
    }

    [Fact]
    public void Automatic_ride_still_arrives_and_can_be_boarded_at_the_far_end()
    {
        var g = Alone();
        var car = g.Place.Car("boat1");
        Me(g).body.At = car.Stops[0];
        Assert.True(Do(g, "ride", car.Id, "1").Ok);
        Run(g, 11f);
        Assert.Equal(Mode.Walk, Me(g).body.mode);
        Assert.Equal(car.Stops[1], Me(g).body.At);
        Assert.True(g.BoardBoat(Me(g), car, 1));
        Assert.True(Do(g, "stepOff").Ok);
        Assert.Equal(car.Stops[1], Me(g).body.At);
    }
}
