#nullable enable
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using StorybookFarm.Gorge;

namespace StorybookFarm.Server.Gorge;

/// <summary>
/// The host of shared farms: Server.exe --gorge [--Gorge:SavePath folder] [--urls http://127.0.0.1:5280].
/// It listens on this computer only. Friends in other houses reach it through a tunnel or a proxy that adds encryption.
/// </summary>
public static class GorgeApp
{
    public const string DefaultUrl = "http://127.0.0.1:5280", Path = "/gorge";
    private static readonly TimeSpan HelloWait = TimeSpan.FromSeconds(8), GoodbyeWait = TimeSpan.FromSeconds(2);

    public static WebApplication Build(string[] args, TimeProvider? clock = null)
    {
        clock ??= TimeProvider.System; var builder = WebApplication.CreateBuilder(args);
        if (string.IsNullOrWhiteSpace(builder.Configuration["Logging:LogLevel:Default"])) builder.Logging.SetMinimumLevel(LogLevel.Warning);
        AppHost.OnlyThisComputer(builder.Configuration, DefaultUrl);
        var folder = builder.Configuration["Gorge:SavePath"]; if (string.IsNullOrWhiteSpace(folder)) folder = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Artifacts", "gorge-farms");
        builder.Services.AddSingleton(sp => new GorgeRooms(folder, 64, sp.GetRequiredService<ILogger<GorgeRooms>>())); builder.Services.AddHostedService(sp => sp.GetRequiredService<GorgeRooms>());
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(10));
        var app = builder.Build(); app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(10), KeepAliveTimeout = TimeSpan.FromSeconds(20) });
        // Guessing codes and filling the disk with farms are both slow this way.
        var knocks = new RequestLimiter(clock, .5, 20); var births = new RequestLimiter(clock, 1 / 300.0, 6);
        app.MapGet("/health", () => "ok");
        app.Map(Path, async (HttpContext context, GorgeRooms rooms) =>
        {
            if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
            var from = Caller(context); if (!knocks.Allow(from, out _)) { context.Response.StatusCode = 429; return; }
            using var socket = await context.WebSockets.AcceptWebSocketAsync(); await Serve(socket, rooms, () => births.Allow(from, out _), app.Lifetime.ApplicationStopping);
        });
        return app;
    }

    public static async Task RunAsync(string[] args) { await using var app = Build(args); await app.StartAsync(); Console.WriteLine("[gorge] waiting for friends at " + string.Join(", ", app.Urls)); await app.WaitForShutdownAsync(); }

    // Behind a tunnel everybody comes from this computer, and the last address in the header is the one the tunnel saw.
    private static string Caller(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress?.ToString() ?? "local"; if (AppHost.IsHostCall(context)) return address;
        var said = context.Request.Headers["CF-Connecting-IP"].ToString(); if (said.Length == 0) said = context.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim(); return IPAddress.TryParse(said, out var real) ? real.ToString() : address;
    }

    private static async Task Serve(WebSocket socket, GorgeRooms rooms, Func<bool> mayFound, CancellationToken stopping)
    {
        using var over = new CancellationTokenSource(); var letters = Channel.CreateBounded<string>(new BoundedChannelOptions(240) { SingleReader = true });
        // Somebody who cannot keep up for eight seconds is let go; their place is kept while they come back.
        void Send(string frame) { if (!letters.Writer.TryWrite(frame)) over.Cancel(); }
        void Close(string why) { letters.Writer.TryWrite("b" + GorgeJson.One.Write(new GorgeBye { key = why })); letters.Writer.TryComplete(); }
        Action<string> send = Send; var writer = Write(socket, letters.Reader, over); GorgeTable? table = null; string? key = null; var said = false;
        try
        {
            using (var patience = CancellationTokenSource.CreateLinkedTokenSource(over.Token, stopping))
            {
                patience.CancelAfter(HelloWait); var hello = await Read(socket, patience.Token); if (hello is not { Length: > 1 } || hello[0] != 'h') return;
                var h = GorgeJson.One.Read<GorgeHello>(hello[1..]); var why = h.version != GorgeWire.Version ? "no.old" : h.secret is not { Length: >= 16 and <= 128 } ? "no.what" : string.IsNullOrWhiteSpace(h.name) ? "no.name" : string.IsNullOrWhiteSpace(h.farm) && !mayFound() ? "no.many" : null;
                if (why is null) { (table, why) = rooms.Find(h.farm); for (var again = 0; table is not null; again++) { key = GorgeRooms.KeyOf(table.Code, h.secret); why = table.Sit(key, Clean(h.name), send, Close); if (why is null) break; var code = table.Code; table = null; if (why == "no.closing" && again < 2) (table, why) = rooms.Find(code); } }
                if (why is not null) { Close(why); await writer.WaitAsync(GoodbyeWait, CancellationToken.None); return; }
            }
            while (await Read(socket, over.Token) is { } frame)
            {
                if (frame.Length < 2) return;
                switch (frame[0])
                {
                    case 'i': table!.Input(key!, GorgeJson.One.Read<GorgeInput>(frame[1..])); break;
                    case 'a': table!.Ask(key!, GorgeJson.One.Read<GorgeAsk>(frame[1..])); break;
                    case 'q': said = true; return;
                    default: return;
                }
            }
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException or JsonException or TimeoutException) { }
        finally
        {
            if (table is not null) { if (said) table.Leave(key!, send); else table.Lost(key!, send); }
            letters.Writer.TryComplete(); try { await writer.WaitAsync(GoodbyeWait, CancellationToken.None); } catch (TimeoutException) { over.Cancel(); }
        }
    }

    // A name is shown on other people's screens, so only what can be read stays in it.
    private static string Clean(string name) { var s = new string(name.Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim(); return s.Length == 0 ? "?" : s; }

    private static async Task Write(WebSocket socket, ChannelReader<string> letters, CancellationTokenSource over)
    {
        try
        {
            await foreach (var frame in letters.ReadAllAsync(over.Token)) await socket.SendAsync(Encoding.UTF8.GetBytes(frame), WebSocketMessageType.Text, true, over.Token);
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived) await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", over.Token);
        }
        catch (Exception e) when (e is OperationCanceledException or WebSocketException) { }
        finally { over.CancelAfter(GoodbyeWait); }
    }

    private static async Task<string?> Read(WebSocket socket, CancellationToken cancel)
    {
        var room = new byte[GorgeWire.LongestAsk]; var had = 0;
        while (true)
        {
            var part = await socket.ReceiveAsync(new ArraySegment<byte>(room, had, room.Length - had), cancel); if (part.MessageType != WebSocketMessageType.Text) return null;
            had += part.Count; if (part.EndOfMessage) return Encoding.UTF8.GetString(room, 0, had); if (had == room.Length) return null;
        }
    }
}
