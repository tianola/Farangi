using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>The fight that -gorgeFight plays in the built game, with the rules alone.</summary>
public class GorgeDrillTests
{
    private readonly ITestOutputHelper _out; public GorgeDrillTests(ITestOutputHelper o) => _out = o;

    [Theory, InlineData("phone1"), InlineData("phone2"), InlineData("phone3"), InlineData("phone4"), InlineData("phone5")]
    public void The_gatherer_loses_somebody_who_hides_hears_a_whistle_takes_something_and_has_to_give_it_back(string spot)
    {
        var wrong = 0; foreach (var seed in new uint[] { 3, 7, 11 })
        {
            var g = Alone(seed); g.State.clock = 600f; var drill = new GorgeDrill(g, "a", GorgeGame.Thief); var ticks = 0; var log = new List<string>(); var act = "";
            foreach (var i in drill.Run(spot)) { g.Input("a", i); g.Step(); g.Events.Clear(); ticks++; if (drill.Foe.act != act) { act = drill.Foe.act; log.Add($"{ticks / 30f:0.0} {act}"); } Assert.True(ticks < 30 * 240, string.Join(", ", log)); }
            _out.WriteLine($"{spot} {seed}: {ticks / 30f:0} s, {drill.Part}, {drill.Ahead:0.0} m behind, chased {drill.Chased:0.0} s, pulled {drill.Pulled:0.0} s | {string.Join(" ", drill.Seen)} | {string.Join("; ", drill.Trouble)} | {string.Join(", ", log)}");
            if (drill.Trouble.Count > 0 || !drill.Seen.SequenceEqual(GorgeDrill.Moments)) wrong++;
        }
        Assert.Equal(0, wrong);
    }
}
