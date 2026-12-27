using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StorybookFarm.Gorge;
using StorybookFarm.Server.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Gorge;

/// <summary>Friends on one farm: first on a table without a network, then over real sockets.</summary>
[Collection(GorgeHeavy.Name)]
public sealed class GorgeTogetherTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gorge-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    // ---- a table and guests with a slow line between them, tick by tick ----

    private sealed class Line
    {
        public readonly GorgeGuest Guest; public readonly string Key; private readonly Queue<(int, string)> _up = new(), _down = new(); private readonly GorgeTable _table; private readonly int _late; private int _now;
        public Line(GorgeTable table, string key, int late)
        {
            _table = table; Key = key; _late = late; Guest = new GorgeGuest(GorgeJson.One, f => _up.Enqueue((_now + late, f))); Assert.Null(table.Sit(key, key, f => _down.Enqueue((_now + _late, f)), _ => { }));
        }
        public void Step(int now, GorgeInput input)
        {
            _now = now; while (_down.Count > 0 && _down.Peek().Item1 <= now) Guest.Heard(_down.Dequeue().Item2); Guest.Step(input);
            while (_up.Count > 0 && _up.Peek().Item1 <= now) { var f = _up.Dequeue().Item2; if (f[0] == 'i') _table.Input(Key, GorgeJson.One.Read<GorgeInput>(f[1..])); else _table.Ask(Key, GorgeJson.One.Read<GorgeAsk>(f[1..])); }
        }
    }

    private GorgeTable Table(GorgeState? state = null) => new("ABCDEFGH", state ?? GorgeGame.Fresh(5), new GorgeSave(Path.Combine(_folder, "ABCDEFGH.json"), s => GorgeJson.One.Write(s), t => GorgeJson.One.Read<GorgeState>(t)));
    private static void Same(Body a, Body b, float near) => Assert.True((a.At - b.At).Length < near, $"{a.At} against {b.At}");

    [Fact]
    public void Own_steps_are_shown_at_once_and_agree_with_the_host()
    {
        var table = Table(); var a = new Line(table, "a", 4); var b = new Line(table, "b", 6); var now = 0; GorgeInput walk = new() { mx = -.3f, mz = 1f, run = true }; for (; now < 8; now++) { table.Step(); a.Step(now, default); b.Step(now, default); }
        var from = a.Guest.Game.Find("a")!.body.At; for (; now < 12; now++) { table.Step(); a.Step(now, walk); b.Step(now, default); } Assert.True((a.Guest.Game.Find("a")!.body.At - from).Length > .08f, "the step waited for the host"); Assert.True((table.Game.Find("a")!.body.At - from).Length < .05f, "the host cannot know yet");
        for (; now < 70; now++) { table.Step(); a.Step(now, walk); b.Step(now, default); } for (; now < 110; now++) { table.Step(); a.Step(now, default); b.Step(now, default); }
        Same(a.Guest.Game.Find("a")!.body, table.Game.Find("a")!.body, .02f); Same(b.Guest.Game.Find("a")!.body, table.Game.Find("a")!.body, .02f); Assert.True(a.Guest.Corrected < .1f, $"pulled back by {a.Guest.Corrected} m");
    }

    [Fact]
    public void A_step_that_comes_late_pulls_nobody_back()
    {
        var table = Table(); var now = 0; var dice = new Random(4); var up = new Queue<(int, string)>(); var down = new Queue<(int, string)>(); int upTo = 0, downTo = 0; int Late(ref int end) => end = Math.Max(end, now + 1 + dice.Next(4)); var guest = new GorgeGuest(GorgeJson.One, f => up.Enqueue((Late(ref upTo), f))); Assert.Null(table.Sit("a", "a", f => down.Enqueue((Late(ref downTo), f)), _ => { }));
        for (; now < 300; now++) { table.Step(); while (down.Count > 0 && down.Peek().Item1 <= now) guest.Heard(down.Dequeue().Item2); guest.Step(now < 20 || now > 260 ? default : new GorgeInput { mx = now % 80 < 40 ? 1f : -1f, run = true }); while (up.Count > 0 && up.Peek().Item1 <= now) { var f = up.Dequeue().Item2; if (f[0] == 'i') table.Input("a", GorgeJson.One.Read<GorgeInput>(f[1..])); } }
        Assert.Equal(0, guest.Corrections); Same(guest.Game.Find("a")!.body, table.Game.Find("a")!.body, .02f);
    }

    [Fact]
    public void Others_move_without_jumps()
    {
        var table = Table(); var a = new Line(table, "a", 2); var b = new Line(table, "b", 5); var now = 0; for (; now < 20; now++) { table.Step(); a.Step(now, default); b.Step(now, default); }
        var last = b.Guest.Game.Find("a")!.body.At; for (; now < 90; now++) { table.Step(); a.Step(now, new GorgeInput { mx = -.3f, mz = 1f, run = true }); b.Step(now, default); var at = b.Guest.Game.Find("a")!.body.At; Assert.True((at - last).Length < GorgeWalk.Run * GorgeGame.Tick * 1.6f, $"a jump of {(at - last).Length} m"); last = at; }
        Assert.True((last - table.Game.Find("a")!.body.At).Length < 2f);
    }

    [Fact]
    public void Whoever_holds_the_rope_stops_a_friends_fall()
    {
        var state = GorgeGame.Fresh(5); var place = GorgeMap.Place; var rope = place.Climbs.First(c => c.Kind == "rope" && c.Shift == null); var table = Table(state); var a = new Line(table, "a", 2); var b = new Line(table, "b", 2);
        foreach (var k in new[] { "a", "b" }) table.Game.Find(k)!.body.At = rope.Head; GorgeReply? hold = null, climb = null; var now = 0; for (; now < 10; now++) { table.Step(); a.Step(now, default); b.Step(now, default); }
        b.Guest.Do(new GorgeAct { verb = "holdRope", target = rope.Id }, r => hold = r); a.Guest.Do(new GorgeAct { verb = "climb", target = rope.Id }, r => climb = r); for (; now < 30; now++) { table.Step(); a.Step(now, default); b.Step(now, default); }
        Assert.True(hold?.Ok, hold?.Key); Assert.True(climb?.Ok, climb?.Key); Assert.Equal(rope.Id, a.Guest.Game.Find("b")!.holding); for (; now < 60; now++) { table.Step(); a.Step(now, new GorgeInput { up = -1f }); b.Step(now, default); }
        var body = table.Game.Find("a")!.body; Assert.Equal(Mode.Climb, body.mode); body.breath = .01f; for (; now < 120; now++) { table.Step(); a.Step(now, default); b.Step(now, default); } Assert.False(body.slipping); Assert.True(body.breath > 5f); Same(a.Guest.Game.Find("a")!.body, body, .15f);
    }

    [Fact]
    public void A_friend_far_away_sees_the_follower_and_holds_him_by_looking()
    {
        var table = Table(); var a = new Line(table, "a", 2); var b = new Line(table, "b", 4); var now = 0; void Run(int ticks, GorgeInput ia, GorgeInput ib) { for (var end = now + ticks; now < end; now++) { table.Step(); a.Step(now, ia); b.Step(now, ib); } }
        Run(10, default, default); var g = table.Game; foreach (var k in new[] { "a", "b" }) { g.Find(k)!.body.At = g.Place.Spot("bed").At; Assert.True(g.Do(k, new GorgeAct { verb = "sleep", target = "bed" }).Ok); } Assert.Equal(2, g.State.day);
        g.Find("a")!.body.At = g.Place.Spot("fixer").At; Assert.True(g.Do("a", new GorgeAct { verb = "job", target = "fixer" }).Ok); g.Find("a")!.body.At = new P3(-5f, -34f, 4f); g.Find("b")!.body.At = new P3(-14f, -34f, 4f);
        GorgeInput away = new() { yaw = -90f }, walk = new() { yaw = -90f, mx = -1f }, back = new() { yaw = 90f }; Run((int)((GorgeGame.HuntLead + 1f) / GorgeGame.Tick), away, away); for (var t = 0; t < 300 && !g.State.hunt.on; t++) Run(1, walk, away); Assert.True(g.State.hunt.on);
        Run(20, away, back); var seen = b.Guest.Game.State.hunt; Assert.True(seen.on); Assert.True((seen.at - g.State.hunt.at).Length < .3f, $"{seen.at} against {g.State.hunt.at}"); var stood = g.State.hunt.at; Run(90, away, back); Assert.True((g.State.hunt.at - stood).Length < .01f, "he walked while a friend looked");
        Run(180, away, away); Assert.False(g.State.hunt.on); Assert.False(b.Guest.Game.State.hunt.on); Assert.Empty(a.Guest.Game.Find("a")!.basket);
    }

    [Fact]
    public void Night_comes_when_everybody_sleeps_and_a_lost_friend_does_not_hold_it_up_for_ever()
    {
        var table = Table(); var a = new Line(table, "a", 1); Action<string> gone = _ => { }; Assert.Null(table.Sit("b", "b", gone, _ => { })); var now = 0; for (; now < 10; now++) { table.Step(); a.Step(now, default); }
        a.Guest.Do(new GorgeAct { verb = "sleep", target = "bed" }, null!); for (; now < 40; now++) { table.Step(); a.Step(now, default); } Assert.Equal(1, table.Game.State.day); Assert.Equal(Mode.Sleep, a.Guest.Game.Find("a")!.body.mode);
        table.Lost("b", gone); for (; now < 60 + GorgeTable.Waiting; now++) { table.Step(); a.Step(now, default); } Assert.Equal(2, table.Game.State.day); Assert.Equal(2, a.Guest.Game.State.day); Assert.Equal(Mode.Walk, a.Guest.Game.Find("a")!.body.mode);
    }

    [Fact]
    public void Too_many_inputs_do_not_make_anybody_faster()
    {
        var table = Table(); Action<string> none = _ => { }; table.Sit("a", "a", none, _ => { }); table.Sit("b", "b", none, _ => { }); var seq = 0; GorgeInput Walk() => new() { mz = 1f, seq = ++seq };
        for (var t = 0; t < 90; t++) { for (var i = 0; i < 5; i++) table.Input("a", Walk()); table.Input("b", new GorgeInput { mz = 1f, seq = t + 1 }); table.Step(); } var home = GorgeMap.Place.Spot("bed").At; float far = (table.Game.Find("a")!.body.At - home).Length, honest = (table.Game.Find("b")!.body.At - home).Length; Assert.True(honest > 1f); Assert.True(far < honest * 1.35f, $"{far} against {honest}");
    }

    [Fact]
    public void A_code_survives_the_way_people_write_it()
    {
        Assert.Equal("ABCD2345", GorgeWire.Code(" abcd-2345 ")); Assert.Null(GorgeWire.Code("ABCD234")); Assert.Null(GorgeWire.Code("../../ab")); Assert.Null(GorgeWire.Code("ABCD1234")); Assert.Null(GorgeWire.Code((string)null!)); Assert.Equal("ABCD 2345", GorgeWire.Shown("ABCD2345"));
    }

    // ---- real sockets ----

    private sealed class Friend : IAsyncDisposable
    {
        public readonly ClientWebSocket Socket = new(); public readonly GorgeGuest Guest; public string Secret = Guid.NewGuid().ToString("N"); private readonly byte[] _room = new byte[256 * 1024]; public int Heard, Bytes;
        public Friend() { Guest = new GorgeGuest(GorgeJson.One, f => Socket.SendAsync(Encoding.UTF8.GetBytes(f), WebSocketMessageType.Text, true, default).GetAwaiter().GetResult()); }
        public async Task<Friend> Go(WebApplication app, string farm, string name) { await Socket.ConnectAsync(new UriBuilder(app.Urls.First()) { Scheme = "ws", Path = GorgeApp.Path }.Uri, default); Guest.Hello(farm, Secret, name); await Until(() => Guest.Ready || Guest.Gone != null); return this; }
        public async Task Until(Func<bool> so)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10)); while (!so())
            {
                var had = 0; WebSocketReceiveResult r; do { r = await Socket.ReceiveAsync(new ArraySegment<byte>(_room, had, _room.Length - had), limit.Token); had += r.Count; } while (!r.EndOfMessage); Assert.Equal(WebSocketMessageType.Text, r.MessageType); Heard++; Bytes += had; Guest.Heard(Encoding.UTF8.GetString(_room, 0, had));
            }
        }
        public ValueTask DisposeAsync() { Socket.Dispose(); return default; }
    }

    private async Task<WebApplication> Host() { var app = GorgeApp.Build(["--urls", "http://127.0.0.1:0", "--Gorge:SavePath", _folder, "--Logging:LogLevel:Default", "None"]); await app.StartAsync(); return app; }

    [Fact]
    public async Task Two_friends_share_a_farm_that_outlives_the_server()
    {
        string code; string secret; await using (var app = await Host())
        {
            await using var a = await new Friend().Go(app, "", "Άννα"); code = a.Guest.Farm; secret = a.Secret; Assert.Equal(8, code.Length); await using var b = await new Friend().Go(app, GorgeWire.Shown(code).ToLowerInvariant(), "Νίκος"); await a.Until(() => a.Guest.Game.Here.Count() == 2); Assert.Equal("Νίκος", a.Guest.Game.Find(b.Guest.Me)!.name);
            for (var i = 0; i < 40; i++) { a.Guest.Step(new GorgeInput { mz = 1f, mx = -.2f }); await Task.Delay(30); } var end = a.Guest.Game.Find(a.Guest.Me)!.ack; await b.Until(() => (b.Guest.Game.Find(a.Guest.Me)!.body.At - GorgeMap.Place.Spot("bed").At).Length > .1f || Step(b)); Assert.DoesNotContain(a.Secret, GorgeJson.One.Write(b.Guest.Game.State)); Assert.True(a.Heard > 0 && end >= 0);
            await app.StopAsync();
        }
        await using (var app = await Host()) { var a = new Friend { Secret = secret }; await a.Go(app, code, "Άννα"); Assert.Null(a.Guest.Gone); Assert.Equal(2, a.Guest.Game.State.players.Count); Assert.Single(a.Guest.Game.Here); await a.DisposeAsync(); }
        static bool Step(Friend f) { f.Guest.Step(default); return false; }
    }

    [Fact]
    public async Task The_door_answers_every_wrong_knock()
    {
        await using var app = await Host(); await using (var x = await new Friend().Go(app, "ZZZZZZZZ", "Άννα")) Assert.Equal("no.farm", x.Guest.Gone); await using (var x = await new Friend().Go(app, "../..", "Άννα")) Assert.Equal("no.farm", x.Guest.Gone); await using (var x = await new Friend().Go(app, "", " ")) Assert.Equal("no.name", x.Guest.Gone);
        await using (var x = await new Friend { Secret = "short" }.Go(app, "", "Άννα")) Assert.Equal("no.what", x.Guest.Gone); await using var first = await new Friend().Go(app, "", "1"); var more = new List<Friend>(); for (var i = 2; i <= 4; i++) more.Add(await new Friend().Go(app, first.Guest.Farm, i.ToString())); await using (var x = await new Friend().Go(app, first.Guest.Farm, "5")) Assert.Equal("no.full", x.Guest.Gone);
        await using (var again = await new Friend { Secret = more[0].Secret }.Go(app, first.Guest.Farm, "2")) { Assert.Null(again.Guest.Gone); await more[0].Until(() => more[0].Guest.Gone != null); Assert.Equal("no.elsewhere", more[0].Guest.Gone); Assert.Equal(4, again.Guest.Game.Here.Count()); } foreach (var m in more) await m.DisposeAsync();
    }

    [Theory]
    [InlineData("i{\"mx\":")]
    [InlineData("a{\"id\":1,\"act\":null}")]
    [InlineData("zzz")]
    [InlineData("a{\"id\":2,\"act\":{\"verb\":\"sell\",\"target\":\"shop\",\"item\":\"moonWire\",\"n\":-5}}")]
    public async Task Rubbish_harms_nobody_else(string rubbish)
    {
        await using var app = await Host(); await using var good = await new Friend().Go(app, "", "a"); await using var bad = await new Friend().Go(app, good.Guest.Farm, "b"); var coins = good.Guest.Game.State.coins; await bad.Socket.SendAsync(Encoding.UTF8.GetBytes(rubbish), WebSocketMessageType.Text, true, default);
        await bad.Socket.SendAsync(new byte[GorgeWire.LongestAsk + 10], WebSocketMessageType.Binary, true, default); var tick = good.Heard; await good.Until(() => good.Heard > tick + 40); Assert.Equal(coins, good.Guest.Game.State.coins); Assert.Null(good.Guest.Gone); Assert.Equal(1, app.Services.GetRequiredService<GorgeRooms>().Open);
    }

    [Fact]
    public async Task An_hour_of_play_is_small_enough_for_a_phone()
    {
        await using var app = await Host(); await using var a = await new Friend().Go(app, "", "a"); await using var b = await new Friend().Go(app, a.Guest.Farm, "b"); a.Bytes = 0; var began = DateTime.UtcNow; for (var i = 0; i < 60; i++) { a.Guest.Step(new GorgeInput { mz = 1f }); await a.Until(() => true); await Task.Delay(33); }
        var heard = a.Heard; await a.Until(() => a.Heard > heard + 30); var perHour = a.Bytes / (DateTime.UtcNow - began).TotalSeconds * 3600 / 1e6; Assert.True(perHour < 120, $"{perHour:0} MB an hour");
    }
}
