using System.Collections.Generic;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownBreathTests
{
    private static GorgeGame Night() { var g = new GorgeGame(GorgeGame.Fresh(5), GorgeMap.Build()); g.Join("a", "P"); g.State.clock = 22 * 60f + 5f; return g; }
    private static PlayerState Me(GorgeGame g) => g.Find("a");
    private static void Stand(GorgeGame g, string spot) { var b = Me(g).body; b.At = g.Place.Spot(spot).At; b.mode = Mode.Walk; }
    private static GorgeReply Do(GorgeGame g, string verb, string target) => g.Do("a", new GorgeAct { verb = verb, target = target });
    private static void OpenShutter(GorgeGame g, int i) => g.GripOf(TownBreath.Shutter(i)).at = .9f;
    private static void Wait(GorgeGame g, bool exhale) { for (var t = 0; t < 30 * 8 && TownBreath.Exhales(g) != exhale; t++) g.Step(); g.Step(); }
    private static void Gather(GorgeGame g, int i) { Stand(g, "town.window" + i); OpenShutter(g, i); g.Step(); g.Step(); Wait(g, false); Wait(g, true); Assert.True(Do(g, "holdJar", "town.window" + i).Ok); }

    [Fact]
    public void The_glass_is_only_given_after_ten()
    {
        var g = Night(); g.State.clock = 12 * 60f; Stand(g, TownBreath.Post);
        Assert.False(Do(g, "takeJar", TownBreath.Post).Ok);
        g.State.clock = 22 * 60f + 1f;
        Assert.True(Do(g, "takeJar", TownBreath.Post).Ok);
        Assert.Equal("a", TownBreath.Holder(g));
    }

    [Fact]
    public void A_house_gives_breath_only_through_an_open_shutter_while_it_breathes_out()
    {
        var g = Night(); Stand(g, TownBreath.Post); Do(g, "takeJar", TownBreath.Post);
        Stand(g, "town.window0"); g.Step();
        Assert.Equal("no.town.shut", Do(g, "holdJar", "town.window0").Key);
        OpenShutter(g, 0); Wait(g, false);
        Assert.Equal("no.town.inhale", Do(g, "holdJar", "town.window0").Key);
        Wait(g, true);
        Assert.True(Do(g, "holdJar", "town.window0").Ok);
        Assert.Equal(1, TownBreath.Full(g));
    }

    [Fact]
    public void Six_houses_lighten_the_weight()
    {
        var g = Night(); Stand(g, TownBreath.Post); Do(g, "takeJar", TownBreath.Post);
        for (var i = 0; i < 6; i++) Gather(g, i);
        Assert.Equal(6, TownBreath.Full(g));
        Stand(g, TownBreath.Post); g.Step(); g.Step();
        Assert.True(Do(g, "hangJar", TownBreath.Post).Ok);
        Assert.True(g.State.Has(TownRig.Breath));
    }

    [Fact]
    public void A_ladder_spills_what_was_gathered()
    {
        var g = Night(); Stand(g, TownBreath.Post); Do(g, "takeJar", TownBreath.Post); Gather(g, 0); Gather(g, 1);
        var b = Me(g).body; b.mode = Mode.Climb; b.on = "wup"; b.along = 2f;
        for (var t = 0; t < 30 * 2; t++) g.Step();
        Assert.True(TownBreath.Full(g) < 2);
    }

    [Fact]
    public void Walking_evenly_keeps_the_glass_full_and_turning_sharply_at_a_run_spills_it()
    {
        var g = Night(); Stand(g, TownBreath.Post); Do(g, "takeJar", TownBreath.Post); Gather(g, 0);
        Stand(g, "town.window1"); g.Step(); g.Step();
        var bot = new GorgeBot(g, "a");
        foreach (var i in bot.Go("town.window5")) { g.Input("a", i); g.Step(); }
        Assert.Equal(1, TownBreath.Full(g));
        Stand(g, "town.window2"); g.Step(); g.Step();
        for (var t = 0; t < 30 * 8 && TownBreath.Full(g) > 0; t++) { g.Input("a", new GorgeInput { seq = 100000 + t, run = true, mx = t / 22 % 2 == 0 ? 1f : -1f }); g.Step(); }
        Assert.Equal(0, TownBreath.Full(g));
    }
}
