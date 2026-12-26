using System.Linq;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeBoardTests
{
    [Theory]
    [InlineData("boat1")]
    [InlineData("boat2")]
    [InlineData("boat4")]
    public void The_dock_offers_manual_boarding_and_the_passenger_can_leave(string id)
    {
        var (game, dock) = AtDock(id);
        var offer = game.Offer("a");
        Assert.Equal("board", offer.Verb);
        Assert.Equal(id, offer.Target);
        Assert.True(Do(game, "a", offer.Verb, offer.Target).Ok);
        Assert.True(game.RideOf(id).manual);
        Assert.Equal(Mode.Ride, game.Find("a").body.mode);
        Assert.Equal(id + ".oarR", game.Offer("a").Target);

        Assert.True(Do(game, "a", "leave", id).Ok);
        Assert.Equal(Mode.Walk, game.Find("a").body.mode);
        Assert.Equal(dock, game.Find("a").body.At);
    }

    [Fact]
    public void A_legacy_request_cannot_dispatch_an_occupied_manual_boat()
    {
        const string id = "boat1";
        var (game, dock) = AtDock(id);
        game.Join("b", "B");
        game.Find("b").body.At = dock;
        Assert.True(Do(game, "a", "board", id).Ok);
        Assert.False(Do(game, "b", "ride", id).Ok);
        Assert.True(game.RideOf(id).manual);
        Assert.Equal(Mode.Walk, game.Find("b").body.mode);

        Assert.True(Do(game, "a", "leave", id).Ok);
        Assert.True(Do(game, "b", "ride", id).Ok);
        Assert.False(game.RideOf(id).manual);
        Assert.Equal(Mode.Ride, game.Find("b").body.mode);
        Assert.Null(game.Offer("b"));
        Assert.False(Do(game, "b", "grip", id + ".oarR").Ok);
    }

    [Fact]
    public void Calling_a_boat_does_not_board_it_when_it_arrives()
    {
        const string id = "boat1";
        var (game, _) = AtDock(id);
        var player = game.Find("a");
        player.body.At = game.Place.Car(id).Stops[1];
        Assert.Equal("callBoat", game.Offer("a").Verb);
        Assert.True(Do(game, "a", "callBoat", id).Ok);
        Assert.Equal(Mode.Walk, player.body.mode);
        Assert.Equal(1, game.State.cars.Single(c => c.id == id).to);
        Assert.False(Do(game, "a", "board", id).Ok);

        for (int tick = 0; tick < 600; tick++) game.Step();
        Assert.Equal("board", game.Offer("a").Verb);
        Assert.False(Do(game, "a", "callBoat", id).Ok);
        Assert.Equal(Mode.Walk, player.body.mode);
    }

    [Fact]
    public void Jump_steps_onto_the_dock_and_the_sinking_boat_keeps_its_script()
    {
        var (game, dock) = AtDock("boat1");
        Assert.True(Do(game, "a", "board", "boat1").Ok);
        game.Input("a", new GorgeInput { jump = true });
        game.Step();
        Assert.Equal(Mode.Walk, game.Find("a").body.mode);
        Assert.Equal(dock, game.Find("a").body.At);

        game.Find("a").body.At = game.Place.Car("boat3").Stops[0];
        game.State.Flag("on.boat3");
        Assert.Equal("ride", game.Offer("a").Verb);
        Assert.False(Do(game, "a", "board", "boat3").Ok);
        Assert.True(Do(game, "a", "ride", "boat3").Ok);
    }

    private static (GorgeGame game, P3 dock) AtDock(string id)
    {
        var game = new GorgeGame(GorgeGame.Fresh(5));
        game.Join("a", "A");
        game.State.Flag("on.moon");
        var dock = game.Place.Car(id).Stops[0];
        game.Find("a").body.At = dock;
        return (game, dock);
    }

    private static GorgeReply Do(GorgeGame game, string who, string verb, string id) =>
        game.Do(who, new GorgeAct { verb = verb, target = id });
}
