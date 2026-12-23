using System.Net;
using Microsoft.AspNetCore.Http;
using StorybookFarm.Protocol;
using StorybookFarm.Server;
using Xunit;

namespace StorybookFarm.Tests;

// The bugs the 2026-12-24 audit reproduced against a green suite, plus the behaviour each fix
// has to leave alone. Every bug has at least one test that failed on 20f31e1.
public sealed class BaseFixTests
{
    private static long Now(TestWorld w) => w.Clock.GetUtcNow().ToUnixTimeMilliseconds();

    // A world on a chosen day at ten in the morning, when the stall is open.
    private static TestWorld On(int day, Func<long, FarmData, FarmData> edit)
    {
        var w = new TestWorld();
        var now = Now(w);
        var start = now - (long)((day + 10 / 24.0) * WorldClock.DaySeconds * 1000);
        w.Store.Save(edit(now, new FarmData { WorldStartUnixMs = start }.Normalize(now)));
        w.Restart();
        return w;
    }

    private static Dictionary<string, ProfileData> People(params ProfileData[] people) =>
        people.ToDictionary(person => person.Name, StringComparer.Ordinal);

    private static Dictionary<string, int> Pack(string item, int count) =>
        new(StringComparer.Ordinal) { [item] = count };

    private static int Carried(TestWorld w, string item, string name = "Farmer") =>
        Inventory.Count(w.Store.Peek()!.Profiles[name].Items, item);

    private static int Stored(TestWorld w, string item) =>
        Inventory.Count(w.Store.Peek()!.Containers[HomeRules.ChestId].Items, item);

    // ---- shop ----

    [Fact]
    public void Buying_from_the_shelf_and_selling_back_never_makes_money()
    {
        for (var season = 0; season < 4; season++)
            foreach (var grade in new[] { .2f, .5f, .8f, 1f })
                foreach (var id in ItemCatalog.ShopCatalog.Stocked())
                {
                    var w = On(season * 7, (now, farm) =>
                    {
                        var profile = ProfileData.Create("Farmer", now) with
                            { Items = new(StringComparer.Ordinal), Quality = new(StringComparer.Ordinal) { [id] = grade } };
                        return farm with { Coins = 200, Profiles = People(profile) };
                    });
                    var token = w.Player().token;
                    w.Walk(token, FarmRules.MarketX, FarmRules.MarketZ);
                    Assert.Equal(season, w.Snapshot(token).world.season);
                    var bought = w.Act(token, new FarmAction { action = "buyItem", item = id, amount = 5 });
                    Assert.True(bought.ok, bought.message);
                    var sold = w.Act(token, new FarmAction { action = season % 2 == 0 ? "sellItem" : "sellAll", item = id });
                    Assert.True(sold.ok, sold.message);
                    Assert.True(sold.farm.coins <= 200,
                        $"{id} at grade {grade} in season {season}: 200 coins became {sold.farm.coins}.");
                }
    }

    [Fact]
    public void Good_cooking_still_pays_for_a_dish_the_stall_does_not_stock()
    {
        var w = On(0, (now, farm) => farm with
        {
            Coins = 0,
            Profiles = People(ProfileData.Create("Farmer", now) with
            {
                Items = Pack("omelette", 1), Quality = new(StringComparer.Ordinal) { ["omelette"] = 1f }
            })
        });
        var token = w.Player().token;
        w.Walk(token, FarmRules.MarketX, FarmRules.MarketZ);
        var sold = w.Act(token, new FarmAction { action = "sellItem", item = "omelette" });
        Assert.True(sold.ok, sold.message);
        Assert.Equal((int)Math.Round(ItemCatalog.Get("omelette").Value * 1.6f), sold.farm.coins);
    }

    [Fact]
    public void The_stall_sells_only_what_is_on_its_shelf()
    {
        var w = On(0, (_, farm) => farm with { Coins = 5000 });
        var token = w.Player().token;
        w.Walk(token, FarmRules.MarketX, FarmRules.MarketZ);
        var shelf = ItemCatalog.ShopCatalog.Stocked();
        foreach (var item in ItemCatalog.All.Where(item => !shelf.Contains(item.Id)))
        {
            var reply = w.Act(token, new FarmAction { action = "buyItem", item = item.Id, amount = 1 });
            Assert.False(reply.ok, item.Id + " was sold: " + reply.message);
            Assert.Equal(5000, reply.farm.coins);
        }
        foreach (var id in shelf)
            Assert.True(w.Act(token, new FarmAction { action = "buyItem", item = id, amount = 1 }).ok, id);
    }

    // ---- combat ----

    [Fact]
    public void A_strike_on_a_player_waits_out_the_last_swing()
    {
        var w = On(0, (now, farm) => farm with
        {
            Profiles = People(ProfileData.Create("A", now) with { Pvp = true },
                ProfileData.Create("B", now) with { Pvp = true })
        });
        var a = w.Player("A").token;
        var b = w.Player("B").token;
        w.Walk(a, 30, -8, b);
        w.Walk(b, 31, -8, a);
        var victim = w.Snapshot(b).players.Single(player => player.name == "B").id;
        ActionReply Strike() => w.Act(a, new FarmAction { action = "strike", target = victim });

        Assert.True(Strike().ok);
        var health = w.Me(b).health;
        for (var i = 0; i < 20; i++) Assert.False(Strike().ok);
        Assert.Equal(health, w.Me(b).health);
        w.Clock.Advance(CombatRules.SwingMs / 1000.0 - .05);
        Assert.False(Strike().ok);
        w.Clock.Advance(.05);
        Assert.True(Strike().ok);
    }

    [Fact]
    public void A_strike_that_could_not_be_saved_does_not_cost_the_swing()
    {
        var w = On(0, (now, farm) => farm with
        {
            Profiles = People(ProfileData.Create("A", now) with { Pvp = true },
                ProfileData.Create("B", now) with { Pvp = true })
        });
        var a = w.Player("A").token;
        var b = w.Player("B").token;
        w.Walk(a, 30, -8, b);
        w.Walk(b, 31, -8, a);
        var strike = new FarmAction
        {
            commandId = Guid.NewGuid().ToString(), action = "strike",
            target = w.Snapshot(b).players.Single(player => player.name == "B").id
        };
        w.Store.FailWrites = true;
        Assert.Equal(503, w.Farm.Act(a, strike).StatusCode);
        w.Store.FailWrites = false;
        var retry = w.Act(a, strike);
        Assert.True(retry.ok, retry.message);
    }

    // ---- loot ----

    private static (ActionReply Reply, EnemyDef Beast) Fell(TestWorld w)
    {
        var token = w.Player().token;
        var beast = GameWorld.Enemies.First(enemy => !enemy.Boss);
        for (var step = 0; step < 4000; step++)
        {
            var farm = w.Snapshot(token);
            var me = farm.players[0];
            var live = farm.enemies.First(enemy => enemy.id == beast.Id);
            double dx = live.x - me.x, dz = live.z - me.z, distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance < 1.5) break;
            w.Clock.Advance(Math.Min(.25, distance / 3.5));
            w.Farm.Move(token, new MoveRequest { x = (float)(dx / distance), z = (float)(dz / distance) });
        }
        var reply = w.Act(token, new FarmAction { action = "attack", enemyId = beast.Id });
        Assert.True(reply.ok, reply.message);
        Assert.StartsWith("Defeated", reply.message);
        return (reply, beast);
    }

    // `free` is how many kilos the pack still takes; the filler is fibre, .05 kg a piece.
    private static TestWorld Hunt(float free, Dictionary<string, int>? chest = null) => On(0, (now, farm) =>
    {
        var fibre = (int)Math.Round((ItemCatalog.DefaultCapacity - free) / ItemCatalog.Get("fiber").Weight);
        var containers = new Dictionary<string, ContainerData>(farm.Containers, StringComparer.Ordinal);
        if (chest is not null) containers[HomeRules.ChestId] = containers[HomeRules.ChestId] with { Items = chest };
        return farm with
        {
            Containers = containers,
            Enemies = farm.Enemies.Select(enemy => enemy with { Health = 1 }).ToArray(),
            Profiles = People(ProfileData.Create("Farmer", now) with { Items = Pack("fiber", fibre) })
        };
    });

    [Fact]
    public void Loot_that_fits_goes_in_the_pack()
    {
        var w = Hunt(5);
        var (reply, beast) = Fell(w);
        Assert.Equal(beast.LootCount, Carried(w, beast.Loot));
        Assert.Equal(0, Stored(w, beast.Loot));
        Assert.DoesNotContain("chest", reply.message);
    }

    [Fact]
    public void Loot_a_full_pack_cannot_take_waits_in_the_cottage_chest()
    {
        var w = Hunt(0);
        var (reply, beast) = Fell(w);
        Assert.Equal(0, Carried(w, beast.Loot));
        Assert.Equal(beast.LootCount, Stored(w, beast.Loot));
        Assert.Contains("cottage chest", reply.message);
    }

    [Fact]
    public void A_nearly_full_pack_takes_its_share_of_the_loot_first()
    {
        var w = Hunt(.5f);
        var (_, beast) = Fell(w);
        Assert.Equal(2, beast.LootCount);
        Assert.Equal(1, Carried(w, beast.Loot));
        Assert.Equal(1, Stored(w, beast.Loot));
    }

    [Fact]
    public void Loot_nothing_can_hold_is_reported_as_left_behind()
    {
        var full = (int)(HomeRules.ChestCapacity(HomeRules.MaxTier) / ItemCatalog.Get("fiber").Weight);
        var w = Hunt(0, Pack("fiber", full));
        var (reply, beast) = Fell(w);
        Assert.Equal(0, Carried(w, beast.Loot) + Stored(w, beast.Loot));
        Assert.Contains("left behind", reply.message);
        Assert.DoesNotContain("Loot:", reply.message);
    }

    // ---- the save routes ----

    [Theory]
    [InlineData("127.0.0.1", null, true)]
    [InlineData("::1", null, true)]
    [InlineData("192.168.1.20", null, false)]
    [InlineData("127.0.0.1", "X-Forwarded-For", false)]
    [InlineData("127.0.0.1", "Forwarded", false)]
    [InlineData("127.0.0.1", "CF-Connecting-IP", false)]
    public void Only_a_direct_call_from_this_computer_counts_as_the_host(string address, string? header, bool host)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);
        if (header is not null) context.Request.Headers[header] = "203.0.113.9";
        Assert.Equal(host, AppHost.IsHostCall(context));
    }

    [Fact]
    public async Task A_tunnelled_caller_cannot_read_the_save_or_wipe_the_farm()
    {
        using var temp = new TempSave();
        var app = AppHost.Build(["--urls", "http://127.0.0.1:0", "--Farm:SavePath", temp.SavePath,
            "--Logging:LogLevel:Default", "None"], new FakeClock());
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(app.Urls)) };
            async Task<HttpStatusCode> Send(HttpMethod method, string route, bool tunnelled)
            {
                using var request = new HttpRequestMessage(method, route);
                if (tunnelled) request.Headers.Add("X-Forwarded-For", "203.0.113.9");
                if (method == HttpMethod.Post)
                    request.Content = new StringContent("{\"confirm\":\"" + NewFarmRequest.Phrase + "\"}",
                        System.Text.Encoding.UTF8, "application/json");
                using var response = await client.SendAsync(request);
                return response.StatusCode;
            }
            Assert.Equal(HttpStatusCode.NotFound, await Send(HttpMethod.Get, "/api/save", true));
            Assert.Equal(HttpStatusCode.NotFound, await Send(HttpMethod.Post, "/api/new-farm", true));
            Assert.Equal(HttpStatusCode.NotFound, await Send(HttpMethod.Get, "/diagnostics", true));
            Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Get, "/api/save", false));
            Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Post, "/api/new-farm", false));
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
