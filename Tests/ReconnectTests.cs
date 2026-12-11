using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using StorybookFarm.Protocol;
using StorybookFarm.Server;
using Xunit;

namespace StorybookFarm.Tests;

// What happens to a client between losing its wire and playing again. The stream tells a client
// its seat is gone (close 4401) and the client re-joins, so the door and the command log have to
// survive a retry storm without eating a seat or applying a command twice.
public sealed class ReconnectTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    private readonly TempSave temp = new();
    private readonly FakeClock clock = new();
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        app = AppHost.Build(["--urls", "http://127.0.0.1:0", "--Farm:SavePath", temp.SavePath,
            "--Logging:LogLevel:Default", "None"], clock);
        await app.StartAsync();
        client = new HttpClient { BaseAddress = new Uri(Assert.Single(app.Urls)), Timeout = TimeSpan.FromSeconds(20) };
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (app is not null) { await app.StopAsync(); await app.DisposeAsync(); }
        temp.Dispose();
    }

    [Fact]
    public async Task A_rejoin_refused_at_the_door_costs_the_player_nothing()
    {
        var iris = await Join("Iris");

        // Her wire dies, and she waits out the reclaim window before knocking again. Meanwhile
        // something has spent the entry budget: her own backoff loop, a second instance, a
        // neighbour on the same address. The door is shut when she gets there.
        clock.Advance(PlayerSession.ReclaimSeconds);
        await ExhaustTheEntryBudget();

        var refused = await client.PostAsJsonAsync("/api/join", new JoinRequest { name = "Iris" }, Json);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
        Assert.Equal("application/json", refused.Content.Headers.ContentType?.MediaType);
        Assert.False(string.IsNullOrWhiteSpace((await refused.Content.ReadFromJsonAsync<ErrorReply>(Json))!.message));

        // The throttle answers before Join runs, so the reclaim inside Join never happened: her
        // old seat is whole, not half-evicted. A door that eats the seat it refused is how a
        // flapping connection locks a player out of their own valley.
        var still = await Get("/api/farm", iris.token);
        Assert.Equal(HttpStatusCode.OK, still.StatusCode);
        Assert.Single((await still.Content.ReadFromJsonAsync<FarmSnapshot>(Json))!.players,
            player => player.name == "Iris");

        // Once the bucket refills the same knock lands: one Iris, playing on a fresh token, and
        // the token she lost is dead.
        clock.Advance(PlayerSession.ReclaimSeconds);
        var again = await client.PostAsJsonAsync("/api/join", new JoinRequest { name = "Iris" }, Json);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var reclaimed = (await again.Content.ReadFromJsonAsync<JoinReply>(Json))!;
        Assert.NotEqual(iris.token, reclaimed.token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Get("/api/farm", iris.token)).StatusCode);
        var roster = await Get("/api/farm", reclaimed.token);
        Assert.Equal(HttpStatusCode.OK, roster.StatusCode);
        Assert.Single((await roster.Content.ReadFromJsonAsync<FarmSnapshot>(Json))!.players,
            player => player.name == "Iris");
    }

    [Fact]
    public void A_command_whose_reply_was_lost_applies_once_when_the_client_retries()
    {
        // The other half of a dropped wire: the command reached the server, the reply did not.
        // The client cannot tell those apart, so it retries with the commandId it already used.
        var world = new TestWorld();
        var farmer = world.Player("Rowan");
        var bed = world.Snapshot(farmer.token).plots.Single(plot => plot.id == 1);
        world.Walk(farmer.token, bed.x, bed.z);
        var before = world.Snapshot(farmer.token);
        var bare = before.plots.Single(plot => plot.id == 1).stage;
        Assert.True(before.seeds > 0, "the starting farm must hand out seeds for this to mean anything.");

        var id = Guid.NewGuid().ToString();
        var first = world.Act(farmer.token, new FarmAction { commandId = id, action = "plant", plotId = 1 });
        Assert.True(first.ok, first.message);
        Assert.Equal(before.seeds - 1, first.farm.seeds);
        var planted = first.farm.plots.Single(plot => plot.id == 1).stage;
        Assert.NotEqual(bare, planted);

        // Same command, three more times. Each one must answer with the receipt the server
        // remembers rather than plant again: a retry storm over a lost reply would otherwise
        // empty the seed bag and move the revision the client gates its snapshots on.
        for (var retry = 0; retry < 3; retry++)
        {
            var replay = world.Act(farmer.token, new FarmAction { commandId = id, action = "plant", plotId = 1 });
            Assert.Equal(first.ok, replay.ok);
            Assert.Equal(first.message, replay.message);
            Assert.Equal(first.farm.revision, replay.farm.revision);
            Assert.Equal(first.farm.seeds, replay.farm.seeds);
        }

        // And the live world agrees with the receipt: one seed gone, one bed planted.
        var now = world.Snapshot(farmer.token);
        Assert.Equal(before.seeds - 1, now.seeds);
        Assert.Equal(first.farm.revision, now.revision);
        Assert.Equal(planted, now.plots.Single(plot => plot.id == 1).stage);

        // A different id is a different command, so the retry rule never swallows real input.
        var second = world.Act(farmer.token, new FarmAction
        {
            commandId = Guid.NewGuid().ToString(), action = "water", plotId = 1
        });
        Assert.True(second.ok, second.message);
        Assert.True(second.farm.revision > first.farm.revision);
    }

    private async Task<JoinReply> Join(string name)
    {
        var response = await client.PostAsJsonAsync("/api/join", new JoinRequest { name = name }, Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JoinReply>(Json))!;
    }

    private async Task<HttpResponseMessage> Get(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
        return await client.SendAsync(request);
    }

    // Spend the unauthenticated budget on something that touches no session, so the next knock
    // at the door is the first thing the throttle refuses.
    private async Task ExhaustTheEntryBudget()
    {
        for (var attempt = 0; attempt < 200; attempt++)
            if ((await client.GetAsync("/health")).StatusCode == HttpStatusCode.TooManyRequests)
                return;
        Assert.Fail("The entry throttle never engaged for unauthenticated traffic.");
    }
}
