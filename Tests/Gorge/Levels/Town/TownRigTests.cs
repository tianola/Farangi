using System.Collections.Generic;
using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class TownRigTests
{
    private static GorgeGame Farm(int people = 1) { var g = new GorgeGame(GorgeGame.Fresh(5), GorgeMap.Build()); for (var i = 0; i < people; i++) g.Join("abcd"[i].ToString(), "P" + i); return g; }

    private static GorgeBot At(GorgeGame g, string who, string grip)
    {
        var b = g.Find(who).body; b.At = g.Place.Grip(grip).At; b.breath = 100f;
        var bot = new GorgeBot(g, who); Assert.True(bot.Do("grip", grip).Ok); return bot;
    }

    private static void Run(GorgeGame g, string who, IEnumerable<GorgeInput> inputs) { foreach (var i in inputs) { g.Input(who, i); g.Step(); } }

    private static void Wiggle(GorgeGame g, GorgeBot bot, int times) { for (var i = 0; i < times; i++) { Run(g, "a", bot.Work("town.pin", .28f, true, 90)); Run(g, "a", bot.Work("town.pin", 0f, true, 90)); } }

    [Fact]
    public void The_mast_pin_is_wedged_until_it_has_been_worked_back_and_forth()
    {
        var g = Farm(); var bot = At(g, "a", "town.pin");
        Run(g, "a", bot.Work("town.pin", 1f, true, 150));
        Assert.True(g.Turned("town.pin") < .5f);
        Assert.False(g.State.Has("town.weight.roof"));
        Wiggle(g, bot, 3);
        Run(g, "a", bot.Work("town.pin", 1f, true, 150));
        Assert.True(g.State.Has("town.weight.roof"));
    }

    [Fact]
    public void The_brake_pin_only_moves_while_somebody_holds_the_brake_off()
    {
        var g = Farm(2); var pin = At(g, "a", "town.brakepin");
        Run(g, "a", pin.Work("town.brakepin", 1f, true, 120));
        Assert.True(g.Turned("town.brakepin") < .2f);

        var holder = At(g, "b", "town.brake");
        for (var t = 0; t < 30 * 20 && !g.State.Has("town.weight.water"); t++)
        {
            g.Input("b", holder.Hand(g.Place.Grip("town.brake"), 1));
            g.Input("a", pin.Hand(g.Place.Grip("town.brakepin"), g.Turned("town.brake") > .7f ? 1 : 0));
            g.Step();
        }
        Assert.True(g.State.Has("town.weight.water"));
    }

    [Fact]
    public void The_brake_falls_shut_when_the_rope_is_let_go()
    {
        var g = Farm(); var bot = At(g, "a", "town.brake");
        Run(g, "a", bot.Work("town.brake", 1f, true, 30 * 15));
        Assert.True(g.Turned("town.brake") > .7f);
        bot.Do("letGo"); Run(g, "a", new[] { bot.Still() }); for (var t = 0; t < 90; t++) g.Step();
        Assert.True(g.Turned("town.brake") < .2f);
    }

    [Fact]
    public void The_hatch_opens_only_when_all_three_weights_are_free()
    {
        var g = Farm();
        g.Set("town.weight.roof"); g.Set("town.weight.water"); g.Step();
        Assert.False(g.Unlocked("town.hatch"));
        g.Set("town.weight.breath"); g.Step(); g.Step();
        Assert.True(g.Unlocked("town.hatch"));
    }
}
