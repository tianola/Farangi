using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    public sealed class GorgeUnityJson : IGorgeJson { public string Write<T>(T value) => JsonUtility.ToJson(value); public T Read<T>(string text) => JsonUtility.FromJson<T>(text); }

    /// <summary>A farm shared with friends, over one socket. When the line breaks it comes back by itself for half a minute.</summary>
    public sealed class GorgeTogether : IGorgeLink
    {
        private const int Longest = 2 * 1024 * 1024; private const float GiveUp = 30f;
        private readonly Uri _where; private readonly string _secret, _name; private readonly GorgeGuest _guest; private readonly ConcurrentQueue<string> _in = new ConcurrentQueue<string>(); private Line _line; private float _broken = -1f, _next; private int _tries; private bool _closed;
        public GorgeGame Game => _guest.Game; public string Me => _guest.Me; public bool Alone => false; public string Trouble { get; private set; } public string Farm => _guest.Farm ?? _code; public bool Ready => _guest.Ready; public bool Over { get; private set; } public bool Broken => _broken >= 0f; public GorgeGuest Guest => _guest; private string _code;

        public GorgeTogether(Uri where, string farm, string secret, string name) { _where = where; _code = farm; _secret = secret; _name = name; _guest = new GorgeGuest(new GorgeUnityJson(), f => _line?.Send(f)); Dial(); }

        /// <summary>What somebody typed as an address, or null. Beyond this computer only an encrypted address is good enough.</summary>
        public static Uri Address(string typed)
        {
            typed = (typed ?? "").Trim(); if (typed.Length == 0) return null; if (!typed.Contains("://")) typed = (typed.StartsWith("localhost") || typed.StartsWith("127.") ? "ws://" : "wss://") + typed; if (!Uri.TryCreate(typed, UriKind.Absolute, out var u) || !string.IsNullOrEmpty(u.UserInfo)) return null;
            var safe = u.Scheme == "wss" || u.Scheme == "https"; if (!safe && !(u.IsLoopback && (u.Scheme == "ws" || u.Scheme == "http"))) return null; return new UriBuilder(u) { Scheme = safe ? "wss" : "ws", Port = u.IsDefaultPort ? -1 : u.Port, Path = "/gorge", Query = "", Fragment = "" }.Uri;
        }

        private void Dial() { while (_in.TryDequeue(out _)) { } _line = new Line(_where, _in); _guest.Hello(_code ?? "", _secret, _name); }

        /// <summary>Every frame: takes what came and looks after the line.</summary>
        public void Pump(float now)
        {
            if (_closed || Over) return; while (_in.TryDequeue(out var f)) { _guest.Heard(f); if (f[0] == 's') { _broken = -1f; _tries = 0; Trouble = null; _code = _guest.Farm; } }
            if (_guest.Gone != null) { Trouble = GorgeText.Of(_guest.Gone); Over = true; _line.Stop(false); return; }
            if (!_line.Down) return; if (_broken < 0f) { _guest.Lost(); _broken = now; _next = now + 1f; _tries = 0; Trouble = "Χάθηκε η σύνδεση. Προσπαθώ ξανά."; }
            if (_guest.Game == null || now - _broken > GiveUp) { Trouble = _guest.Game == null ? "Ο διακομιστής δεν απαντάει." : "Η σύνδεση δεν γύρισε. Η φάρμα είναι αποθηκευμένη εκεί."; Over = true; return; }
            if (now >= _next) { _tries++; _next = now + Mathf.Min(8f, 1f + _tries * 1.5f); Dial(); }
        }

        public void Step(GorgeInput input) { if (!Broken && !Over) _guest.Step(input); }
        public void Do(GorgeAct act, Action<GorgeReply> then) => _guest.Do(act, then);
        public List<GorgeEvent> Take() => _guest.Take();
        /// <summary>Breaks the line on purpose, to see it come back.</summary>
        public void Cut() => _line.Stop(false);
        public void Close() { if (_closed) return; _closed = true; _line.Stop(true); }

        /// <summary>One socket and its two loops. Nothing here touches Unity.</summary>
        private sealed class Line
        {
            private readonly ClientWebSocket _socket = new ClientWebSocket(); private readonly BlockingCollection<string> _out = new BlockingCollection<string>(400); private readonly CancellationTokenSource _over = new CancellationTokenSource(); private readonly ConcurrentQueue<string> _in; private int _down;
            public bool Down => Volatile.Read(ref _down) != 0;

            public Line(Uri where, ConcurrentQueue<string> into) { _in = into; Task.Run(() => Run(where)); }
            public void Send(string frame) { if (!Down && !_out.IsAddingCompleted) _out.TryAdd(frame); }
            public void Stop(bool goodbye) { if (goodbye) Send("q{}"); _out.CompleteAdding(); _over.CancelAfter(goodbye ? 1500 : 1); }

            private async Task Run(Uri where)
            {
                try
                {
                    using (var patience = CancellationTokenSource.CreateLinkedTokenSource(_over.Token)) { patience.CancelAfter(8000); await _socket.ConnectAsync(where, patience.Token).ConfigureAwait(false); }
                    var writer = Task.Run(Write); await Read().ConfigureAwait(false); _over.Cancel(); await writer.ConfigureAwait(false);
                }
                catch (Exception) { } // whatever went wrong, the line is down and Pump decides what follows
                finally { Volatile.Write(ref _down, 1); _socket.Dispose(); }
            }

            private async Task Write() { try { foreach (var f in _out.GetConsumingEnumerable(_over.Token)) await _socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(f)), WebSocketMessageType.Text, true, _over.Token).ConfigureAwait(false); } catch (Exception) { _over.Cancel(); } }

            private async Task Read()
            {
                var room = new byte[64 * 1024]; var had = 0; while (true)
                {
                    using (var quiet = CancellationTokenSource.CreateLinkedTokenSource(_over.Token)) // the host speaks fifteen times a second, so ten silent seconds are a dead line
                    {
                        quiet.CancelAfter(10000); var part = await _socket.ReceiveAsync(new ArraySegment<byte>(room, had, room.Length - had), quiet.Token).ConfigureAwait(false); if (part.MessageType != WebSocketMessageType.Text) return; had += part.Count; if (part.EndOfMessage) { if (had > 0) _in.Enqueue(Encoding.UTF8.GetString(room, 0, had)); had = 0; } else if (had == room.Length) { if (had >= Longest) return; Array.Resize(ref room, had * 2); }
                    }
                }
            }
        }
    }
}
