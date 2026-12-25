using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Mistakes that were found once, kept here so that they do not come back.</summary>
[Collection(GorgeHeavy.Name)]
public class GorgeBugTests
{
    [Fact]
    public void Who_left_on_a_bridge_that_turned_away_comes_back_to_firm_ground()
    {
        var g = Alone(); Assert.True(g.Join("b", "Νίκος").Ok); var turn = g.State.shifts.First(s => s.id == "turnA"); turn.now = 2; Me(g, "b").body.At = g.Place.Decks.First(d => d.Id == "bridgeA2").World(0f, 0f); g.Leave("b"); turn.now = 0; Assert.True(g.Join("b", "Νίκος").Ok);
        var b = Me(g, "b").body; Assert.True(g.Ground.Stand(b.x, b.y, b.z, out _), "stands on nothing at " + b.At);
    }

    [Fact]
    public void A_parcel_that_somebody_left_behind_late_is_not_late_for_the_next()
    {
        var g = Alone(); Assert.True(g.Join("b", "Νίκος").Ok); Stand(g, "depot", "b"); Assert.True(Do(g, "takeParcel", "depot", key: "b").Ok); var parcel = g.State.parcels.First(x => x.by == "b"); var time = parcel.left; parcel.left = 0f; g.Leave("b"); Assert.Null(parcel.by); Assert.Equal(time, parcel.left);
    }

    [Fact]
    public void Who_asks_while_the_line_is_gone_hears_it_and_nothing_stays_open()
    {
        var sent = new List<string>(); var guest = new GorgeGuest(GorgeJson.One, sent.Add); var g = Alone(); guest.Heard("w" + GorgeJson.One.Write(new GorgeWelcome { farm = "ABCDEFGH", me = "a", most = 4 })); var whole = "s" + GorgeJson.One.Write(new GorgeWhole { tick = 1, state = g.State, here = { "a" } }); guest.Heard(whole);
        GorgeReply? said = null; guest.Do(new GorgeAct { verb = "eat" }, r => said = r); Assert.Null(said); guest.Lost(); Assert.Equal("no.link", said?.Key); // the answer went down with the line
        said = null; guest.Do(new GorgeAct { verb = "eat" }, r => said = r); Assert.Equal("no.link", said?.Key); guest.Heard(whole); said = null; guest.Do(new GorgeAct { verb = "eat" }, r => said = r); Assert.Null(said);
    }
}
