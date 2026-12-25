#nullable enable
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using StorybookFarm.Gorge;

namespace StorybookFarm.Server.Gorge;

/// <summary>All the farms of this server. A farm is opened when somebody comes and put away when everybody has gone.</summary>
public sealed class GorgeRooms : BackgroundService
{
    private readonly object _door = new();
    private readonly ConcurrentDictionary<string, GorgeTable> _open = new(StringComparer.Ordinal);
    private readonly string _folder; private readonly int _most; private readonly ILogger<GorgeRooms> _log;
    public int Open => _open.Count;
    public int Present => _open.Values.Sum(t => t.Present);

    public GorgeRooms(string folder, int most, ILogger<GorgeRooms> log) { _folder = Path.GetFullPath(folder); _most = most; _log = log; Directory.CreateDirectory(_folder); }

    /// <summary>What others may know a person by. The secret itself never leaves this method.</summary>
    public static string KeyOf(string farm, string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(farm + "\n" + secret)))[..16];

    private GorgeSave SaveOf(string code) => new(Path.Combine(_folder, code + ".json"), s => GorgeJson.One.Write(s), t => GorgeJson.One.Read<GorgeState>(t));

    /// <summary>A new farm for an empty code, the farm of the code otherwise.</summary>
    public (GorgeTable? Table, string? Why) Find(string? typed)
    {
        lock (_door)
        {
            var fresh = string.IsNullOrWhiteSpace(typed); var code = fresh ? New() : GorgeWire.Code(typed); if (code is null) return (null, "no.farm");
            if (_open.TryGetValue(code, out var table)) return (table, null);
            if (_open.Count >= _most) return (null, "no.many");
            var save = SaveOf(code); GorgeState? state = null;
            if (fresh) state = GorgeGame.Fresh(BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)) | 1u);
            else
            {
                var from = save.Load(out state);
                if (from is GorgeSave.From.Broken or GorgeSave.From.Newer) { _log.LogError("Farm {Code} does not open: {From}", code, from); return (null, "no.broken"); }
                if (state is null) return (null, "no.farm");
            }
            return (_open[code] = new GorgeTable(code, state, save), null);
        }
    }

    private string New() { string code; do code = GorgeWire.Code(RandomNumberGenerator.GetBytes(GorgeWire.CodeLength)); while (File.Exists(Path.Combine(_folder, code + ".json"))); return code; }

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(10)); var clock = Stopwatch.StartNew(); double done = 0; var idle = 0;
        try
        {
            while (await timer.WaitForNextTickAsync(stopping))
            {
                var behind = clock.Elapsed.TotalSeconds - done; if (behind > .5) { done += behind - .5; } // after a long stall time is lost, not raced through
                while (clock.Elapsed.TotalSeconds - done >= GorgeGame.Tick)
                {
                    done += GorgeGame.Tick;
                    foreach (var table in _open.Values) Safely(table, table.Step);
                    if (++idle >= 30) { idle = 0; foreach (var table in _open.Values) if (table.Empty) PutAway(table, false); }
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private void Safely(GorgeTable table, Action what)
    {
        try { what(); } catch (Exception e) { _log.LogError(e, "Farm {Code} had trouble", table.Code); } // one farm's trouble stays its own
    }

    private void PutAway(GorgeTable table, bool force) { lock (_door) Safely(table, () => { if (table.Shut(force)) _open.TryRemove(table.Code, out _); }); }

    public override async Task StopAsync(CancellationToken cancel) { await base.StopAsync(cancel); foreach (var table in _open.Values) PutAway(table, true); }
}
