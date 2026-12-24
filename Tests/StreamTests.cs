using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using StorybookFarm.Protocol;
using StorybookFarm.Server;
using Xunit;

namespace StorybookFarm.Tests;

// /api/stream pushes the same snapshot GET /api/farm returns, so a client can drop polling.
public sealed class StreamTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    private readonly TempSave temp = new();
    private WebApplication app = null!;
    private HttpClient client = null!;
    private Uri baseUri = null!;

    public async Task InitializeAsync()
    {
        app = AppHost.Build(["--urls", "http://127.0.0.1:0", "--Farm:SavePath", temp.SavePath,
            "--Farm:StreamHz", "20", "--Logging:LogLevel:Default", "None"], TimeProvider.System);
        await app.StartAsync();
        baseUri = new Uri(Assert.Single(app.Urls));
        client = new HttpClient { BaseAddress = baseUri, Timeout = TimeSpan.FromSeconds(10) };
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (app is not null) { await app.StopAsync(); await app.DisposeAsync(); }
        temp.Dispose();
    }

    private async Task<JoinReply> Join(string name)
    {
        var response = await client.PostAsync("/api/join", new StringContent(
            JsonSerializer.Serialize(new JoinRequest { name = name }, Json), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JoinReply>(Json))!;
    }

    private async Task<ClientWebSocket> Open(string token)
    {
        var socket = new ClientWebSocket();
        socket.Options.SetRequestHeader("Authorization", "Bearer " + token);
        var uri = new UriBuilder(baseUri) { Scheme = "ws", Path = "/api/stream" }.Uri;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await socket.ConnectAsync(uri, timeout.Token);
        return socket;
    }

    private static async Task<FarmSnapshot> Receive(ClientWebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var message = new MemoryStream();
        var buffer = new byte[16 * 1024];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, timeout.Token);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return JsonSerializer.Deserialize<FarmSnapshot>(message.ToArray(), Json)!;
    }

    [Fact]
    public async Task A_joined_player_receives_a_stream_of_their_own_snapshots()
    {
        var join = await Join("Iris");
        using var socket = await Open(join.token);

        var first = await Receive(socket);
        var second = await Receive(socket);
        var third = await Receive(socket);

        Assert.Contains(first.players, player => player.name == "Iris");
        Assert.True(third.serverUnixMs >= second.serverUnixMs && second.serverUnixMs >= first.serverUnixMs,
            "frames must arrive in time order.");
        Assert.True(third.serverUnixMs > first.serverUnixMs, "the stream must keep sending fresh snapshots.");
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    [Fact]
    public async Task A_stream_shows_a_move_made_over_http()
    {
        var join = await Join("Iris");
        using var socket = await Open(join.token);
        var before = (await Receive(socket)).players.Single(p => p.name == "Iris");

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/move")
        {
            Content = new StringContent(JsonSerializer.Serialize(new MoveRequest { x = 1, z = 0 }, Json),
                Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", join.token);
        await Task.Delay(150);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);

        PlayerSnapshot after = before;
        for (var frame = 0; frame < 20 && after.x == before.x; frame++)
            after = (await Receive(socket)).players.Single(p => p.name == "Iris");
        Assert.NotEqual(before.x, after.x);
    }

    [Fact]
    public async Task An_unknown_token_is_refused_before_the_upgrade()
    {
        var error = await Assert.ThrowsAnyAsync<WebSocketException>(() => Open(new string('a', 64)));
        Assert.Contains("401", error.Message);
    }

    [Fact]
    public async Task A_plain_get_is_told_to_open_a_websocket()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/stream")).StatusCode);
    }

    private HttpRequestMessage Post(string route, object body, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    // Drain frames until the server closes, and report with what code.
    private static async Task<WebSocketCloseStatus?> ReceiveUntilClose(ClientWebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var buffer = new byte[16 * 1024];
        while (socket.State is WebSocketState.Open or WebSocketState.CloseSent)
        {
            var result = await socket.ReceiveAsync(buffer, timeout.Token);
            if (result.MessageType == WebSocketMessageType.Close) break;
        }
        return socket.CloseStatus;
    }

    [Fact]
    public async Task A_session_that_ends_closes_its_stream_with_the_code_that_means_join_again()
    {
        var join = await Join("Iris");
        using var socket = await Open(join.token);
        Assert.Contains((await Receive(socket)).players, player => player.name == "Iris");

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(Post("/api/leave", new { }, join.token))).StatusCode);

        // A client left waiting on a socket that will never speak again is the reconnect bug
        // this code exists to prevent: the close itself has to say "your seat is gone".
        var closed = await ReceiveUntilClose(socket);
        Assert.Equal(SnapshotStream.SessionExpired, closed);
        Assert.Equal(4401, (int)closed!.Value);
    }

    [Fact]
    public async Task A_throttled_command_flood_does_not_interrupt_the_stream()
    {
        var join = await Join("Iris");
        using var socket = await Open(join.token);
        var before = await Receive(socket);

        // Sent in parallel: one at a time, a busy machine stays under the refill rate and is never throttled.
        var throttled = false;
        for (var round = 0; round < 12 && !throttled; round++)
        {
            var replies = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ =>
                client.SendAsync(Post("/api/move", new MoveRequest { x = 0, z = 0 }, join.token))));
            throttled = replies.Any(reply => (int)reply.StatusCode == 429);
        }
        Assert.True(throttled, "the session bucket must bound a runaway command loop.");

        // The limiter protects the world lock from a command flood. It is not a reason to stop
        // telling a player what the world looks like — and a client whose state channel died
        // under its own retry storm is a client that retries harder.
        var after = await Receive(socket);
        Assert.Equal(WebSocketState.Open, socket.State);
        Assert.Contains(after.players, player => player.name == "Iris");
        Assert.True(after.serverUnixMs >= before.serverUnixMs);
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    [Fact]
    public async Task An_open_stream_is_presence_enough_to_keep_a_session_alive()
    {
        // What lets the client stop posting ten times a second while the player stands still:
        // the stream reads the session every frame, and that read is what the idle prune looks
        // at. The clock is driven in steps, the way real time arrives, so the stream touches the
        // session in between — a single jump would only prove a fake clock can outrun a timer.
        var clock = new FakeClock();
        using var save = new TempSave();
        var quiet = AppHost.Build(["--urls", "http://127.0.0.1:0", "--Farm:SavePath", save.SavePath,
            "--Farm:StreamHz", "20", "--Logging:LogLevel:Default", "None"], clock);
        await quiet.StartAsync();
        try
        {
            var uri = new Uri(Assert.Single(quiet.Urls));
            using var http = new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(10) };
            var response = await http.PostAsync("/api/join", new StringContent(
                JsonSerializer.Serialize(new JoinRequest { name = "Wren" }, Json), Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var join = (await response.Content.ReadFromJsonAsync<JoinReply>(Json))!;

            using var socket = new ClientWebSocket();
            socket.Options.SetRequestHeader("Authorization", "Bearer " + join.token);
            using (var connecting = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                await socket.ConnectAsync(new UriBuilder(uri) { Scheme = "ws", Path = "/api/stream" }.Uri,
                    connecting.Token);
            await Receive(socket);

            // Keep reading, the way a client does. A reader that stops is not a quiet client:
            // the socket's buffer fills, the server's send blocks, and the stream stops reading
            // the session at all — which is how the first version of this test pruned its own
            // player and claimed the presence rule was broken.
            using var drain = new CancellationTokenSource();
            var reading = Task.Run(async () =>
            {
                var buffer = new byte[64 * 1024];
                try
                {
                    while (socket.State == WebSocketState.Open && !drain.IsCancellationRequested)
                        if ((await socket.ReceiveAsync(buffer, drain.Token)).MessageType == WebSocketMessageType.Close)
                            break;
                }
                catch (OperationCanceledException) { }
                catch (WebSocketException) { }
            });

            // Twice the idle window, and not one request from the client.
            for (var step = 0; step < 24; step++)
            {
                clock.Advance(10);
                await Task.Delay(120);
            }

            var farm = new HttpRequestMessage(HttpMethod.Get, "/api/farm");
            farm.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", join.token);
            var still = await http.SendAsync(farm);
            Assert.Equal(HttpStatusCode.OK, still.StatusCode);
            Assert.Equal(WebSocketState.Open, socket.State);
            Assert.Contains((await still.Content.ReadFromJsonAsync<FarmSnapshot>(Json))!.players,
                player => player.name == "Wren");
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
            await reading;
        }
        finally
        {
            await quiet.StopAsync();
            await quiet.DisposeAsync();
        }
    }
}
