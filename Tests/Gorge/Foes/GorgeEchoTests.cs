using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>It hears a walk that never changes, loses one that does, and is only hit while it listens to something else.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeEchoTests
{
    private readonly ITestOutputHelper _out; public GorgeEchoTests(ITestOutputHelper o) => _out = o; private const float T = GorgeGame.Tick; private static readonly P3 Nest = new(-12f, -104f, 28f);
    private static GorgeGame In(uint seed = 7) { var g = Alone(seed); Me(g).body.At = Nest; Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); Me(g).safe = 0f; return g; }
    // Walks round the nest. Whoever breaks the step stands still for a moment after a few of them.
    private static GorgeInput Round(PlayerState p, float time, bool breaks) { var d = p.body.At - Nest; var a = MathF.Atan2(d.x, d.z) + .5f; var to = Nest + new P3(MathF.Sin(a) * 3.2f, 0f, MathF.Cos(a) * 3.2f); var w = to - p.body.At; var l = MathF.Max(.1f, MathF.Sqrt(w.x * w.x + w.z * w.z)); return breaks && time % 2.1f > 1.3f ? default : new GorgeInput { mx = w.x / l, mz = w.z / l, yaw = MathF.Atan2(w.x, w.z) * 180f / MathF.PI }; }

    [Fact]
    public void A_steady_walk_is_found_and_a_broken_one_is_lost()
    {
        int Lost(bool breaks) { var lost = 0; for (uint seed = 1; seed <= 20; seed++) { var g = In(seed); var p = Me(g); p.body.At = Nest + new P3(0f, 0f, 3.2f); g.Rouse(GorgeGame.Echo, Nest + new P3(-6f, 0f, 3f)); var t = 0f; for (; t < 40f && !g.Events.Any(e => e.kind == "robbed"); t += T) { p.safe = 0f; g.Input("a", Round(p, t, breaks)); g.Step(); } if (t < 40f) lost++; } return lost; }
        var steady = Lost(false); var broken = Lost(true); _out.WriteLine($"steady lost {steady} of 20, broken lost {broken} of 20"); Assert.True(steady >= 16); Assert.True(broken <= 4);
    }

    [Fact]
    public void It_takes_the_steps_first_and_then_the_whistle_and_the_voice()
    {
        var g = In(); var p = Me(g); var got = new List<string>(); for (var n = 0; n < 3; n++) { g.State.foes.Clear(); g.Events.Clear(); p.body.At = Nest; p.body.mode = Mode.Walk; p.body.breath = 100f; g.Rouse(GorgeGame.Echo, Nest + new P3(1f, 0f, 0f)); for (var t = 0; t < 30 * 15 && !g.Events.Any(e => e.kind == "robbed"); t++) { p.safe = 0f; g.Step(); } got.Add(g.State.foes.Single().part); }
        Assert.Equal(new[] { "sound.steps", "sound.whistle", "sound.voice" }, got);
    }

    [Fact]
    public void A_blow_on_wood_comes_back_after_four_beats_and_only_then_it_can_be_hit()
    {
        var g = In(); var p = Me(g); var wood = g.Place.Blocks.Single(b => b.Look == "trunk" && b.Y == -104f); var f = g.Rouse(GorgeGame.Echo, new P3(wood.X - 3f, -104f, wood.Z - 3f)); f.act = "listen"; var life = f.life; void Swing(FoeState x) { for (var t = 0; t < 60 && MathF.Abs(g.PulseOf(p).Off(g.Now + T)) > T * .6f; t++) g.Step(); p.body.dazed = 0f; p.body.mode = Mode.Walk; p.body.At = x.at + new P3(0f, 0f, 1.2f); g.Input("a", new GorgeInput { strike = true, yaw = 180f }); g.Step(); }
        Swing(f); Assert.Equal(life, f.life); Assert.Contains(g.Events, e => e.kind == "slipped"); Assert.True((f.at - p.body.At).Length > 1.8f);
        g = In(); p = Me(g); f = g.Rouse(GorgeGame.Echo, new P3(wood.X - 3.5f, -104f, wood.Z - 3.5f)); p.body.At = new P3(wood.X, -104f, wood.Z + 1.6f); g.Input("a", new GorgeInput { strike = true, yaw = 180f }); g.Step(); Assert.Contains(g.Events, e => e.kind == "knock"); var struck = g.Now; p.body.At = Nest + new P3(6f, 0f, 3f);
        for (var t = 0; t < 30 * 10 && !g.Events.Any(e => e.kind == "echoed"); t++) { p.safe = 1f; g.Step(); } Assert.InRange(g.Now - struck, 4.7, 4.95); Assert.Equal("elsewhere", f.act); Swing(f); Assert.True(f.life < life, "it was struck while it listened to the wood"); Assert.DoesNotContain(g.Events, e => e.kind == "slipped");
    }

    [Fact]
    public void It_whistles_back_and_nothing_is_left_over_when_it_is_gone()
    {
        var g = In(); var p = Me(g); var f = g.Rouse(GorgeGame.Echo, Nest + new P3(-5f, 0f, 0f)); Assert.True(Do(g, "whistle").Ok); Run(g, 1f); Assert.DoesNotContain(g.Events, e => e.kind == "echoWhistle"); Run(g, 1.7f); Assert.Single(g.Events, e => e.kind == "echoWhistle"); Assert.Equal("forest", g.HomeOf(GorgeGame.Echo)); Assert.True(g.Knows(GorgeGame.Mute));
    }
}
