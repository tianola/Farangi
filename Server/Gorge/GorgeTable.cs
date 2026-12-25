#nullable enable
using StorybookFarm.Gorge;

namespace StorybookFarm.Server.Gorge;

/// <summary>One open farm and the people at it. Every call is made under the table's own lock.</summary>
public sealed class GorgeTable
{
    public const int MostKnown = 12, Waiting = 20 * 30, SaveEvery = 30 * 30;

    private sealed class Seat
    {
        public Action<string>? Send; public Action<string>? Close;
        public int Alone;          // ticks since the connection went away
        public double Budget = 20; // inputs that may still come at once
    }

    private readonly object _gate = new();
    private readonly GorgeSave _save;
    private readonly Dictionary<string, Seat> _seats = new(StringComparer.Ordinal);
    private int _tick, _sent = -1, _sinceSave; private bool _closed;
    public string Code { get; }
    public GorgeGame Game { get; }

    public GorgeTable(string code, GorgeState state, GorgeSave save)
    {
        Code = code; _save = save; Game = new GorgeGame(state);
    }

    /// <summary>Nobody is here and nobody is expected back.</summary>
    public bool Empty { get { lock (_gate) return _seats.Count == 0; } }
    public int Present { get { lock (_gate) return _seats.Count; } }

    /// <summary>Takes a place, or the same person's old one. Null means yes.</summary>
    public string? Sit(string key, string name, Action<string> send, Action<string> close)
    {
        lock (_gate)
        {
            if (_closed) return "no.closing";
            if (_seats.TryGetValue(key, out var old))
            {
                old.Close?.Invoke("no.elsewhere"); // the newest connection of a person wins
                old.Send = send; old.Close = close; old.Alone = 0;
            }
            else
            {
                if (Game.Find(key) is null && Game.State.players.Count >= MostKnown) return "no.full";
                var reply = Game.Join(key, name); if (!reply.Ok) return reply.Key;
                _seats[key] = new Seat { Send = send, Close = close };
            }
            send("w" + GorgeJson.One.Write(new GorgeWelcome { farm = Code, me = key, most = GorgeGame.Most }));
            send(Whole()); return null;
        }
    }

    /// <summary>The connection went away. The place is kept for a while, in case it was only the network.</summary>
    public void Lost(string key, Action<string> send)
    {
        lock (_gate) { if (_seats.TryGetValue(key, out var seat) && seat.Send == send) { seat.Send = null; seat.Close = null; seat.Alone = 0; } }
    }

    /// <summary>Somebody said they are going.</summary>
    public void Leave(string key, Action<string> send)
    {
        lock (_gate) { if (_seats.TryGetValue(key, out var seat) && seat.Send == send) { _seats.Remove(key); Game.Leave(key); Spread(); } }
    }

    public void Input(string key, GorgeInput input)
    {
        lock (_gate) { if (_seats.TryGetValue(key, out var seat) && seat.Budget >= 1) { seat.Budget--; Game.Input(key, input); } }
    }

    public void Ask(string key, GorgeAsk ask)
    {
        lock (_gate)
        {
            if (!_seats.TryGetValue(key, out var seat)) return;
            var reply = Game.Do(key, ask.act); Spread(); // the change first, so the answer is read with the new state in hand
            seat.Send?.Invoke("r" + GorgeJson.One.Write(new GorgeAnswer { id = ask.id, ok = reply.Ok, key = reply.Key }));
        }
    }

    public void Step()
    {
        lock (_gate)
        {
            if (_closed || _seats.Count == 0) return; _tick++;
            foreach (var (key, seat) in _seats.ToArray())
            {
                seat.Budget = Math.Min(20, seat.Budget + 1.1); // a little more than one a tick, for clocks that run fast
                if (seat.Send is null && ++seat.Alone > Waiting) { _seats.Remove(key); Game.Leave(key); }
            }
            Game.Step(); Spread();
            if (_tick % 2 == 0) All("m" + GorgeJson.One.Write(GorgeMoves.Of(Game, _tick)));
            if (++_sinceSave >= SaveEvery) Save();
        }
    }

    private string Whole() => "s" + GorgeJson.One.Write(new GorgeWhole { tick = _tick, state = Game.State, here = Game.Here.Select(p => p.key).ToList() });

    private void Spread()
    {
        if (Game.Revision != _sent) { _sent = Game.Revision; All(Whole()); }
        if (Game.Events.Count == 0) return;
        All("e" + GorgeJson.One.Write(new GorgeNews { events = Game.Events })); Game.Events.Clear();
    }

    private void All(string frame) { foreach (var seat in _seats.Values) seat.Send?.Invoke(frame); }

    // The clock and the bodies move on without a new revision, so a table with people at it is always worth writing.
    private void Save() { _sinceSave = 0; _save.Store(Game.State); }

    /// <summary>Writes the farm and lets nobody in any more. False when somebody sat down meanwhile.</summary>
    public bool Shut(bool force)
    {
        lock (_gate)
        {
            if (_closed) return true; if (!force && _seats.Count > 0) return false;
            foreach (var (key, seat) in _seats.ToArray()) { Game.Leave(key); seat.Close?.Invoke("no.closing"); }
            _seats.Clear(); Save(); _closed = true; return true;
        }
    }
}
