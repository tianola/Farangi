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
        ride.manual = true;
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
        Assert.True(shown.manual);
        Assert.Equal(-1, shown.dock);
        Assert.Equal(ride.boat.at, shown.boat.at);
        Assert.Equal(ride.boat.velocity, shown.boat.velocity);
        Assert.Equal(ride.boat.roll, shown.boat.roll);
        Assert.Equal("boat1.oarR", guest.Game.Find("rower")!.body.on);
        Assert.NotSame(ride.boat, moves.rides.Find(x => x.id == "boat1")!.boat);
    }
}
