using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Pulling over a slow line: the guest sees its own hands at once, and both agree how it ended.</summary>
[Collection(GorgeHeavy.Name)]
public sealed class GorgeTugLineTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gorge-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    [Theory, InlineData(1), InlineData(3), InlineData(6)]
    public void A_guest_pulls_with_its_own_hands(int late)
    {
        var table = new GorgeTable("ABCDEFGH", GorgeGame.Fresh(5), new GorgeSave(Path.Combine(_folder, "ABCDEFGH.json"), s => GorgeJson.One.Write(s), t => GorgeJson.One.Read<GorgeState>(t))); var up = new Queue<(int at, string f)>(); var down = new Queue<(int at, string f)>(); var now = 0;
        var guest = new GorgeGuest(GorgeJson.One, f => up.Enqueue((now + late, f))); Assert.Null(table.Sit("a", "Άννα", f => down.Enqueue((now + late, f)), _ => { }));
        void Go(int ticks, Func<GorgeInput> input) { for (var end = now + ticks; now < end; now++) { table.Step(); while (down.Count > 0 && down.Peek().at <= now) guest.Heard(down.Dequeue().f); guest.Step(input()); while (up.Count > 0 && up.Peek().at <= now) { var f = up.Dequeue().f; if (f[0] == 'i') table.Input("a", GorgeJson.One.Read<GorgeInput>(f[1..])); else table.Ask("a", GorgeJson.One.Read<GorgeAsk>(f[1..])); } } }
        var g = table.Game; g.Find("a").body.At = g.Place.Spot("phone1").At; Go(30, () => default); var foe = g.Rouse(GorgeGame.Thief, g.Find("a").body.At + new P3(1f, 0f, 0f), "a", 9); foe.act = "open"; foe.time = -2f; Go(late * 2 + 2, () => default); Assert.Equal("pull", guest.Game.FightOffer("a").Verb);
        GorgeReply? said = null; guest.Do(new GorgeAct { verb = "pull" }, r => said = r); Go(late * 2 + 2, () => new GorgeInput { hy = 1f }); Assert.True(said?.Ok, said?.Key); var mine = guest.Game.Find("a").body; Assert.Equal(foe.id, GorgeGame.TugOf(mine));
        Go(1, () => new GorgeInput { hy = .3f }); Assert.Equal(.3f, guest.Game.Find("a").body.hy, 2); var hand = 1f; var down2 = true; Go(150, () => { hand = down2 ? hand - .055f : hand + .2f; if (hand < -1f) down2 = false; if (hand > 1f) down2 = true; return new GorgeInput { hy = Math.Clamp(hand, -1f, 1f) }; });
        Go(late * 2 + 6, () => default); Assert.DoesNotContain(foe, g.State.foes); Assert.Equal(Mode.Walk, g.Find("a").body.mode); Assert.Equal(Mode.Walk, guest.Game.Find("a").body.mode); Assert.True((g.Find("a").body.At - guest.Game.Find("a").body.At).Length < .1f); Assert.DoesNotContain(guest.Game.State.foes, f => f.id == foe.id && f.act != "gone");
    }
}
