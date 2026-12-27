using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>It gives everybody their own blows back, and each has to be answered with the same one.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeChoirTests
{
    private static readonly P3 Nest = new(-12f, -104f, 28f);
    internal static (GorgeGame g, FoeState f) Awake(uint seed = 7) { var g = Alone(seed); Me(g).body.At = Nest; Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; Assert.True(g.WakeChoir(Nest + new P3(0f, 0f, 1.5f), Me(g))); Assert.False(g.WakeChoir(Nest, Me(g))); return (g, g.State.foes.Single()); }

    [Fact]
    public void It_falls_silent_when_each_blow_is_answered_and_the_sounds_stay()
    {
        var (g, f) = Awake(); var p = Me(g); p.body.loss[Sense.Sound] = .4f; var fight = new GorgeFighter(g, "a", GorgeFighter.Hand.Careful, 1); for (var t = 0; t < 30 * 60 && !g.Choired; t++) { g.Input("a", fight.Next()); g.Step(); } Assert.True(g.Choired, $"{f.life} {string.Join(",", g.Events.Select(e => e.kind + ":" + e.key).TakeLast(12))}"); Assert.Equal(4, g.Events.Count(e => e.kind == "choirQuiet")); Assert.Equal(0f, p.body.loss[Sense.Sound]); Assert.False(g.WakeChoir(Nest, p));
        var thief = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f), "a"); for (var t = 0; t < 30 * 20; t++) { p.safe = 0f; p.body.breath = 100f; g.Step(); } Assert.Equal(0f, p.body.loss[Sense.Sound]); Assert.Contains(g.Events, e => e.kind == "reach");
    }

    [Fact]
    public void It_throws_back_what_was_struck_before_and_a_wrong_answer_does_not_count()
    {
        var (g, f) = Awake(); f.act = "gone"; Run(g, .1f); var p = Me(g); var foe = g.Rouse(GorgeGame.Thief, p.body.At + new P3(0f, 0f, 1.3f), "a", 90); for (var n = 0; n < 4; n++) { foe.at = p.body.At + new P3(0f, 0f, 1.3f); foe.act = "listen"; p.body.mode = Mode.Walk; p.body.swing = 0f; p.body.breath = 90f; p.safe = 9f; for (var t = 0f; GorgeStroke.Hand(Swung.Under, t, out var x, out var y); t += GorgeGame.Tick) { g.Input("a", new GorgeInput { holds = true, hx = x, hy = y }); g.Step(); } Run(g, .4f); }
        g.State.foes.Clear(); g.Events.Clear(); p.safe = 0f; p.body.At = Nest; Assert.True(g.WakeChoir(Nest + new P3(0f, 0f, 1.5f), p)); f = g.State.foes.Single(); for (var t = 0; t < 30 * 10 && f.act != "wind"; t++) g.Step(); Assert.Equal(Swung.Under, f.part);
        var life = f.life; g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.Equal(life, f.life); Assert.Contains(g.Events, e => e.kind == "choirLouder");
    }
}
