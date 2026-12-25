using StorybookFarm.Gorge;
using Xunit;
using Xunit.Abstractions;

namespace StorybookFarm.Tests.Gorge;

[Collection(GorgeHeavy.Name)]
public class GorgeBotTests(ITestOutputHelper output)
{
    private sealed record Life(GorgeGame Game, GorgeBot Bot, List<float> Ends, List<int> Worth, int Missed);

    private Life Live(string style, uint seed, int days)
    {
        var g = new GorgeGame(GorgeGame.Fresh(seed)); g.Join("a", "Άννα"); var bot = new GorgeBot(g, "a") { Style = style }; var ends = new List<float>(); var worth = new List<int>(); var missed = 0; var wrong = 0;
        for (var day = 1; day <= days; day++)
        {
            var clock = 0f; var loss = 0f; var low = 0f; var line = new List<string>();
            foreach (var input in bot.Day()) { clock = g.State.clock; g.Input("a", input); g.Step(); var b = g.Find("a").body; loss = MathF.Max(loss, b.loss[Sense.Colour]); low = MathF.Min(low, b.y); foreach (var e in g.Events) if (e.kind is "missed" or "lost" or "collapse" or "stolen") { line.Add(e.kind); if (e.kind == "missed") missed++; } g.Events.Clear(); }
            ends.Add(clock); worth.Add(g.State.coins + (2400 - g.State.debt.left)); if (g.State.day != day + 1) wrong++;
            output.WriteLine($"{style} {seed} day {day}: to bed {clock / 60:0.0}h coins {g.State.coins} due {g.State.debt.due} left {g.State.debt.left} colour lost {loss:0.00} lowest {low:0} parcels {bot.Parcels} finds {bot.Finds} slips {bot.Slips} {string.Join(" ", line)}");
        }
        output.WriteLine(string.Join("; ", bot.Trouble)); Assert.Equal(0, wrong); return new Life(g, bot, ends, worth, missed);
    }

    [Theory, InlineData(GorgeBot.Farmer), InlineData(GorgeBot.Courier), InlineData(GorgeBot.Explorer)]
    public void Every_way_of_life_gets_through_the_days(string style)
    {
        foreach (var seed in new uint[] { 1, 2 }) { var life = Live(style, seed, 12); Assert.Empty(life.Bot.Trouble); Assert.All(life.Ends, e => Assert.True(e < GorgeGame.Night)); Assert.Equal(0, life.Missed); Assert.Equal(0, life.Bot.Slips); }
    }

    [Fact]
    public void Going_down_pays_better_than_staying_up()
    {
        int After(string style) => Live(style, 5, 8).Worth[^1];
        var farm = After(GorgeBot.Farmer); var town = After(GorgeBot.Courier); var down = After(GorgeBot.Explorer); Assert.True(farm < town && town < down, $"{farm} {town} {down}");
    }
}
