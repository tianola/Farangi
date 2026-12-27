using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Players that play themselves weigh every fight: somebody who has understood it wins, somebody who only strikes does not, and the way down gets harder without a leap.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeCurveTests
{
    private readonly ITestOutputHelper _out; public GorgeCurveTests(ITestOutputHelper o) => _out = o;
    private static readonly (string level, string spot)[] Levels = { ("farm", "bench"), ("town", "phone1"), ("fronts", "phone2"), ("rave", "desk"), ("forest", "phone3"), ("stage", "phone4"), ("sea", "phone5"), ("bottom", "phone6") };

    // Won: everything that came is gone, nothing got away with anything, and nobody lost their face.
    private static bool Won(string spot, GorgeFighter.Hand hand, uint seed, params string[] kinds)
    {
        var g = Alone(seed); g.State.clock = 12 * 60f; g.State.marks.Add(new MarkState { id = "road.loaded", n = 99 }); g.State.marks.Add(new MarkState { id = "road.tied", n = 99 }); g.State.marks.Add(new MarkState { id = "road.unpaid", n = 99 }); Stand(g, spot); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); var p = Me(g); p.safe = 0f; var from = p.body.At; var mine = new List<FoeState>();
        for (var n = 0; n < kinds.Length; n++) for (var a = 0; a < 24; a++) { var w = (a + n * 5 + (int)seed * 3) * .2618f; var far = 5.5f - a % 3; var at = from + new P3(MathF.Sin(w) * far, 0f, MathF.Cos(w) * far); if (!g.Ground.Stand(at.x, at.y, at.z, out var y)) continue; at.y = y; if (kinds[n] == GorgeGame.Choir) { g.WakeChoir(at, p); mine.Add(g.State.foes[^1]); } else mine.Add(g.Rouse(kinds[n], at, p.key)); break; }
        var fight = new GorgeFighter(g, "a", hand, (int)seed); for (var t = 0; t < 30 * 75; t++) { if (fight.Takes() is { } verb) Do(g, verb); g.Input("a", fight.Next()); g.Step(); if (p.twin || g.Events.Any(e => e.kind == "tookAway")) return false; if ((GorgeMap.Party(from) ? mine : g.State.foes).All(f => f.act is "gone" or "sits" or "leave" or "sleep")) return true; } return false;
    }
    private static int Wins(string spot, GorgeFighter.Hand hand, int of, params string[] kinds) { var won = 0; for (uint seed = 1; seed <= of; seed++) if (Won(spot, hand, seed, kinds)) won++; return won; }

    [Theory, InlineData(GorgeGame.Thief, "phone2"), InlineData(GorgeGame.Horn, "phone2"), InlineData(GorgeGame.Echo, "phone3"), InlineData(GorgeGame.Mute, "phone5"), InlineData(GorgeGame.Unpaid, "phone4"), InlineData(GorgeGame.Choir, "phone3")]
    public void Whoever_understands_a_foe_wins_and_whoever_only_strikes_does_not(string kind, string spot)
    {
        int good = Wins(spot, GorgeFighter.Hand.Careful, 20, kind), blind = Wins(spot, GorgeFighter.Hand.Blind, 20, kind); _out.WriteLine($"{kind}: careful {good}, blind {blind} of 20"); Assert.True(good >= 16, $"careful {good}"); Assert.True(blind <= 6, $"blind {blind}");
    }

    [Fact]
    public void Two_at_once_ask_more_of_a_beginner_the_deeper_it_is_and_never_too_much_of_somebody_careful()
    {
        var beginner = new Dictionary<string, int>(); foreach (var (level, spot) in Levels) { int alone = Wins(spot, GorgeFighter.Hand.Beginner, 20, GorgeGame.Thief), two = Wins(spot, GorgeFighter.Hand.Beginner, 20, GorgeGame.Thief, GorgeGame.Thief), good = Wins(spot, GorgeFighter.Hand.Careful, 20, GorgeGame.Thief, GorgeGame.Thief), one = Wins(spot, GorgeFighter.Hand.Careful, 20, GorgeGame.Thief); beginner[level] = two; _out.WriteLine($"{level}: a beginner wins {alone} against one and {two} against two, somebody careful {one} and {good}, of 20"); Assert.True(one >= 16, level); /* the beat of the town is four seconds and its ramps are many: two are too much there, and combat.md sends one */ Assert.True(good >= (level == "town" ? 12 : 16), level); Assert.True(alone >= 13, level); Assert.True(alone >= two, level); }
        Assert.True(beginner["farm"] > beginner["fronts"]); Assert.True(beginner["fronts"] > beginner["sea"]); Assert.True(beginner["sea"] >= beginner["bottom"]);
    }

    [Fact]
    public void With_the_heart_unplugged_nobody_begins_but_whoever_is_struck_answers()
    {
        foreach (var struck in new[] { false, true }) { var g = Alone(3); g.State.flags.Add("heart.pull"); Stand(g, "phone2"); Run(g, .1f); g.State.foes.Clear(); var p = Me(g); p.safe = 0f; var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(1.2f, 0f, 0f), "a", 40); if (struck) { g.Input("a", new GorgeInput { strike = true, yaw = 90f }); g.Step(); } g.Events.Clear(); for (var t = 0; t < 30 * 20; t++) { p.safe = 0f; g.Step(); } Assert.Equal(struck, g.Events.Any(e => e.kind == "reach")); }
    }
}
