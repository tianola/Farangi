using StorybookFarm.Gorge;
using Xunit;
using static StorybookFarm.Tests.Gorge.GorgeRulesTests;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Fights in every level: who stays where, where one wakes, and that losing opens nothing.</summary>
public class GorgeArenaTests
{
    // A spot to fight on in each level, and the level it lies in.
    public static readonly TheoryData<string, string> Grounds = new() { { "farm", "phone0" }, { "town", "phone1" }, { "fronts", "phone2" }, { "forest", "phone3" }, { "stage", "phone4" }, { "sea", "phone5" }, { "bottom", "phone6" } };
    private static GorgeGame In(string spot, uint seed = 7) { var g = Alone(seed); Stand(g, spot); Run(g, .1f); g.State.foes.Clear(); g.Events.Clear(); return g; }
    private static void Lose(GorgeGame g) { var p = Me(g); for (var t = 0; t < 30 * 60 && !g.Events.Any(e => e.kind == "fell"); t++) { p.body.breath = MathF.Min(p.body.breath, 10f); p.safe = 0f; g.Step(); } Assert.Contains(g.Events, e => e.kind == "fell"); }

    [Theory, MemberData(nameof(Grounds))]
    public void Every_level_has_a_fight_and_losing_it_opens_nothing(string level, string spot)
    {
        var g = In(spot); var p = Me(g); Assert.Equal(level, g.Place.LevelAt(p.body.At).Id); var gates = g.State.flags.Where(f => f.StartsWith("gate.") || f.StartsWith("gift.") || f.StartsWith("did.")).ToArray(); var deepest = p.deepest; var ways = new GorgeRoute(g.Place, _ => 0).All(p.body.At);
        var f = g.Rouse(GorgeGame.Thief, p.body.At + new P3(.4f, 0f, 0f)); Assert.Equal(level, f.level); Lose(g); g.Step();
        Assert.Equal(gates, g.State.flags.Where(x => x.StartsWith("gate.") || x.StartsWith("gift.") || x.StartsWith("did.")).ToArray()); Assert.Equal(deepest, p.deepest, 2); Assert.Equal(level, g.Place.LevelAt(p.body.At).Id); Assert.False(GorgeMap.Party(p.body.At)); Assert.DoesNotContain("party", g.State.flags);
        Assert.True(g.Ground.Stand(p.body.x, p.body.y, p.body.z, out _)); Assert.Contains(ways, w => (w - p.body.At).Length < 1.5f); Assert.NotNull(new GorgeRoute(g.Place, _ => 0).Find(p.body.At, g.Place.Spot("bed").At));
    }

    [Theory, MemberData(nameof(Grounds))]
    public void The_face_that_was_lost_walks_about_where_it_was_lost_and_comes_back(string level, string spot)
    {
        var g = In(spot); var p = Me(g); g.Rouse(GorgeGame.Thief, p.body.At + new P3(.4f, 0f, 0f)); Lose(g); Assert.True(p.twin); Run(g, 1f); var twin = Assert.Single(g.State.foes, f => f.kind == GorgeGame.Twin); Assert.Equal(level, twin.level); Assert.True((twin.at - g.Place.Spot(spot).At).Length < 6f);
        var again = new GorgeGame(System.Text.Json.JsonSerializer.Deserialize<GorgeState>(Text(g.State), new System.Text.Json.JsonSerializerOptions { IncludeFields = true })!); again.Join("a", "Άννα"); Assert.Empty(again.State.foes); Stand(again, spot); Run(again, 1f); twin = Assert.Single(again.State.foes, f => f.kind == GorgeGame.Twin); Assert.Equal(level, twin.level);
        var me = Me(again); for (var t = 0; t < 30 * 90 && me.twin && twin?.act != GorgeGame.Kneels; t++) { me.body.breath = 100f; me.safe = 0f; twin = again.State.foes.FirstOrDefault(f => f.kind == GorgeGame.Twin); if (twin != null) { again.State.foes.RemoveAll(f => f != twin); me.body.mode = Mode.Walk; me.body.dazed = 0f; me.body.At = twin.at; } var pulse = again.PulseOf(me); again.Input("a", new GorgeInput { strike = MathF.Abs(pulse.Off(again.Now + GorgeGame.Tick)) < .05f }); again.Step(); }
        Assert.Equal(GorgeGame.Kneels, twin!.act); again.TakeFace(); Assert.False(me.twin); Assert.DoesNotContain(again.State.marks, m => m.id.StartsWith("foes.twin."));
    }

    [Fact]
    public void A_foe_lives_where_it_stands_and_waits_for_nobody_else()
    {
        var g = In("phone1"); var f = g.Rouse(GorgeGame.Horn, Me(g).body.At + new P3(1f, 0f, 0f)); Run(g, 3f); Assert.Contains(f, g.State.foes);
        Stand(g, "phone2"); Run(g, 1f); Assert.Contains(f, g.State.foes); Stand(g, "phone1"); Run(g, 3f); Assert.Contains(f, g.State.foes); Stand(g, "phone2"); Run(g, 3f); Assert.DoesNotContain(f, g.State.foes);
    }

    [Fact]
    public void A_fight_in_one_level_never_reaches_into_another()
    {
        var g = In("phone1"); g.Join("b", "Βασίλης"); Stand(g, "phone3", "b"); g.Step(); var f = g.Rouse(GorgeGame.Thief, g.Place.Spot("phone3").At + new P3(1f, 0f, 0f)); for (var t = 0; t < 300 && f.act != "flee"; t++) g.Step(); Assert.Equal("b", f.of); Assert.All(Me(g).body.loss, l => Assert.Equal(0f, l)); Assert.Equal(.3f, Me(g, "b").body.loss[Sense.Sound], 1);
    }

    [Fact]
    public void Nobody_can_wake_a_foe_that_nobody_has_written_and_one_from_a_newer_game_just_leaves()
    {
        var g = In("phone1"); Assert.Throws<ArgumentException>(() => g.Rouse("dragon", Me(g).body.At)); g.State.foes.Add(new FoeState { id = 9, kind = "dragon", at = Me(g).body.At }); g.Step(); Assert.Empty(g.State.foes); Assert.All(Me(g).body.loss, l => Assert.Equal(0f, l));
    }

    private sealed class Stump : GorgeFoe { public override string Kind => "stump"; public override int Life => 2; public override void Step(GorgeGame g, FoeState f) { if (Beats(g, f)) f.step++; } public override bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) { if (strong) return false; Tell(g, f, "hollow", by); return true; } }
    private sealed class Yard : GorgeLevel, IGorgeFights
    {
        public sealed class Own : GorgeArena { public Own() { Beat = new GorgePulse(2.4f); } public override P3? Wake(GorgeGame g, PlayerState p) => new P3(302f, 0f, 2f); public override bool Safe(GorgeGame g, P3 at) => at.x > 308f; public override IEnumerable<GorgeFoe> Foes => new[] { new Stump() }; }
        public GorgeArena Arena { get; } = new Own(); public override string Id => "yard"; public override int Layer => 1; public override bool Apart => true; public override IEnumerable<Realm> Realms => new[] { new Realm { Low = new P3(299f, -2f, -1f), High = new P3(311f, 9f, 11f) } }; public override void Map(GorgePlace p) => p.Flat("yard", 300f, 0f, 310f, 10f, 0f);
    }

    [Fact]
    public void A_level_brings_its_own_pulse_waking_and_foes_without_touching_the_base()
    {
        var place = GorgeMap.Build(); place.Add(new Yard()); var g = new GorgeGame(GorgeGame.Fresh(3), place); g.Join("a", "A"); var p = Me(g); p.body.At = new P3(305f, 0f, 5f); g.Step(); Assert.Equal(2.4f, g.PulseOf(p).Every);
        var f = g.Rouse("stump", p.body.At + new P3(0f, 0f, 1f)); Assert.Equal(2, f.life); Run(g, 7.3f); Assert.InRange(f.step, 5, 7); g.Events.Clear(); while (MathF.Abs(g.PulseOf(p).Off(g.Now + GorgeGame.Tick)) < .6f) g.Step(); g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.Contains(g.Events, e => e.kind == "hollow"); Assert.Equal(2, f.life);
        Run(g, .5f); while (MathF.Abs(g.PulseOf(p).Off(g.Now + GorgeGame.Tick)) > .03f) g.Step(); g.Input("a", new GorgeInput { strike = true }); g.Step(); Assert.Contains(g.Events, e => e.kind == "foeDown");
        p.body.At = new P3(309f, 0f, 5f); var t = g.Rouse(GorgeGame.Thief, p.body.At + new P3(-1f, 0f, 0f)); Run(g, 5f); Assert.Null(t.has); p.body.At = new P3(305f, 0f, 5f); g.State.foes.Clear(); g.Rouse(GorgeGame.Thief, p.body.At + new P3(1f, 0f, 0f)); Lose(g); Assert.True(P3.Flat(p.body.At, new P3(302f, 0f, 2f)) < .5f);
    }
}
