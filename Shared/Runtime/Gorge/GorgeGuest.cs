using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// One player's side of a shared farm. The host decides everything. Own steps are shown at once with the same rules and
    /// put right when the host answers; everybody else is shown a moment late, between two things the host really said.
    /// </summary>
    public sealed class GorgeGuest
    {
        private const float Behind = 4f, Fade = .88f; private const int Kept = 24, Unanswered = 90;
        private readonly IGorgeJson _json; private readonly Action<string> _send; private readonly List<GorgeInput> _pending = new List<GorgeInput>(); private readonly List<GorgeMoves> _seen = new List<GorgeMoves>(); private readonly Dictionary<int, Action<GorgeReply>> _asked = new Dictionary<int, Action<GorgeReply>>(); private readonly List<GorgeEvent> _news = new List<GorgeEvent>();
        private int _seq, _ask; private bool _down; private float _view;
        public GorgeGame Game { get; private set; } public string Me { get; private set; } public string Farm { get; private set; } public string Gone { get; private set; } public bool Ready => Game != null && Gone == null;
        /// <summary>The largest correction of the own body so far, in metres. For checks.</summary>
        public float Corrected { get; private set; } public int Corrections { get; private set; } public string Farthest { get; private set; } public readonly Dictionary<string, int> Slips = new Dictionary<string, int>(); // corrections by what the body was doing

        public GorgeGuest(IGorgeJson json, Action<string> send) { _json = json; _send = send; }
        public void Hello(string farm, string secret, string name) => _send("h" + _json.Write(new GorgeHello { farm = farm, secret = secret, name = name }));

        /// <summary>The line is gone. Whoever still waits for an answer hears so, because it will never come.</summary>
        public void Lost() { _down = true; var waiting = new List<Action<GorgeReply>>(_asked.Values); _asked.Clear(); foreach (var then in waiting) then?.Invoke(GorgeReply.No("no.link")); }

        // ---- what the host says ----

        public void Heard(string frame)
        {
            if (string.IsNullOrEmpty(frame)) return; var body = frame.Substring(1);
            switch (frame[0])
            {
                case 'w': var w = _json.Read<GorgeWelcome>(body); Me = w.me; Farm = w.farm; break;
                case 's': _down = false; Whole(_json.Read<GorgeWhole>(body)); break;
                case 'm': if (Game != null) Moves(_json.Read<GorgeMoves>(body)); break;
                case 'e': _news.AddRange(_json.Read<GorgeNews>(body).events); break;
                case 'r': var r = _json.Read<GorgeAnswer>(body); if (_asked.TryGetValue(r.id, out var then)) { _asked.Remove(r.id); then?.Invoke(new GorgeReply(r.ok, r.key)); } break;
                case 'b': Gone = _json.Read<GorgeBye>(body).key; break;
            }
        }

        private void Whole(GorgeWhole w)
        {
            var first = Game == null; var bodies = first ? new Dictionary<string, Body>() : Game.State.players.ToDictionary(p => p.key, p => p.body); if (first) Game = new GorgeGame(w.state, restoreSaved: false); else Game.Replace(w.state); if (_seen.Count > 0 && _seen[_seen.Count - 1].tick > w.tick) { _seen.Clear(); _view = w.tick; } // the host began again
            foreach (var p in Game.State.players) p.here = w.here.Contains(p.key); if (first) { _view = w.tick; _seq = Game.Find(Me)?.ack ?? 0; }
            var said = GorgeMoves.Of(Game, w.tick); foreach (var p in Game.State.players) if (p.here && bodies.TryGetValue(p.key, out var shown)) p.body = shown; Moves(said); // a body stays the same object from the first day to the last
        }

        private void Moves(GorgeMoves m)
        {
            foreach (var p in m.players) { p.body.holds = GorgeSwing.Read(p.arm, out var arm); p.body.arm = arm; }
            if (_seen.Count > 0 && _seen[_seen.Count - 1].tick == m.tick) _seen.RemoveAt(_seen.Count - 1); _seen.Add(m); if (_seen.Count > Kept) _seen.RemoveAt(0); var s = Game.State; s.clock = m.clock;
            for (var i = 0; i < s.shifts.Count && i < m.shifts.Length; i++) s.shifts[i].now = m.shifts[i]; for (var i = 0; i < s.people.Count && i < m.people.Length; i++) s.people[i].place = m.people[i]; s.other.on = m.other; s.other.of = m.of; s.other.at = m.at; s.other.yaw = m.yaw; s.hunt.on = m.hunt; s.hunt.at = m.hunter; s.hunt.yaw = m.turned; s.rave.hush = m.hush; s.foes = m.foes ?? new List<FoeState>(); s.movers = m.movers ?? new List<MoverState>(); for (var i = 0; i < s.grips.Count && m.grips != null && i < m.grips.Length; i++) { s.grips[i].at = m.grips[i]; if (m.turning != null && i < m.turning.Length) s.grips[i].speed = m.turning[i]; }
            var said = m.players.FirstOrDefault(p => p.key == Me); var me = Game.Find(Me); if (said == null || me == null) return; _pending.RemoveAll(i => i.seq <= said.ack); if (!Own(said.body)) return;
            var was = me.body.At; var known = me.body.mode == said.body.mode; me.body.Set(said.body); me.ack = said.ack;
            RideState shown = null; if (me.body.mode == Mode.Grip) foreach (var ride in m.rides) if (Game.Drives(me, ride.id)) { shown = Game.RideOf(ride.id); ApplyRide(ride); }
            foreach (var i in _pending) Game.Foresee(me, i);
            if (shown != null && Game.RideOf(shown.id) is { } put) { var slip = shown.Shown() - put.boat.at; if (slip.Length < 2f) { put.slip = slip; put.swung = GorgeRides.Wrap(shown.Looks() - put.boat.yaw); Game.Gather(put.id); } }
            var off = (me.body.At - was).Length; if (known && off > .02f && off < 4f) { Corrections++; if (off > Corrected) { Corrected = off; Farthest = $"{me.body.mode} at {me.body.At}, minute {Game.State.clock:0}, from {was}"; } Slips.TryGetValue(me.body.mode, out var had); Slips[me.body.mode] = had + 1; }
        }

        // On a car or asleep the host moves the body, so it is shown like the car itself.
        private static bool Own(Body b) => b.mode == Mode.Walk || b.mode == Mode.Climb || Mode.Aloft(b.mode) || b.mode == Mode.Grip || b.mode == Mode.Led;

        // ---- what the player does ----

        /// <summary>One tick, thirty times a second.</summary>
        public void Step(GorgeInput input)
        {
            if (!Ready) return; input.seq = ++_seq; _send("i" + _json.Write(input)); _pending.Add(input); if (_pending.Count > Unanswered) _pending.RemoveAt(0);
            var me = Game.Find(Me); var last = _seen.Count > 0 ? _seen[_seen.Count - 1] : null; var said = last?.players.FirstOrDefault(p => p.key == Me); if (me != null && said != null && Own(said.body)) Game.Foresee(me, input);
            Game.State.clock += GorgeGame.Tick; foreach (var h in Game.State.hoists) if (h.left > 0f) h.left = MathF.Max(.01f, h.left - GorgeGame.Tick); foreach (var p in Game.State.parcels) if (p.by != null && p.left > 0f) p.left = MathF.Max(.01f, p.left - GorgeGame.Tick);
            if (last != null) Others(last);
            foreach (var ride in Game.State.rides) if (Game.Drives(me, ride.id)) { ride.slip = new P3(ride.slip.x * Fade, ride.slip.y * Fade, ride.slip.z * Fade); ride.swung *= Fade; Game.Gather(ride.id); }
        }

        private void Others(GorgeMoves last)
        {
            _view += 1f; var off = last.tick - Behind - _view; _view += MathF.Abs(off) > 20f ? off : off * .06f; var b = _seen.FindIndex(m => m.tick >= _view); if (b < 0) b = _seen.Count - 1; var a = Math.Max(0, b - 1); GorgeMoves from = _seen[a], to = _seen[b]; var t = to.tick > from.tick ? Math.Clamp((_view - from.tick) / (to.tick - from.tick), 0f, 1f) : 1f;
            for (var i = 0; i < Game.State.cars.Count && i < to.cars.Length && i < from.cars.Length; i++) if (!Game.Drives(Game.Find(Me), Game.State.cars[i].id)) Game.State.cars[i].at = from.cars[i] + (to.cars[i] - from.cars[i]) * t;
            var self = Game.Find(Me);
            foreach (var ride in to.rides)
            {
                if (Game.Drives(self, ride.id)) continue;
                var previous = from.rides.FirstOrDefault(r => r.id == ride.id);
                var display = ride.Copy();
                if (previous != null && (previous.boat.at - ride.boat.at).Length < 3f)
                {
                    display.boat.at = P3.Between(previous.boat.at, ride.boat.at, t);
                    var turn = ride.boat.yaw - previous.boat.yaw;
                    var period = 2f * MathF.PI;
                    display.boat.yaw = previous.boat.yaw + (turn - period * MathF.Round(turn / period)) * t;
                    display.boat.roll = previous.boat.roll + (ride.boat.roll - previous.boat.roll) * t;
                }
                ApplyRide(display);
            }
            foreach (var p in to.players)
            {
                if (p.key == Me && Own(last.players.FirstOrDefault(x => x.key == Me)?.body ?? p.body)) continue; var who = Game.Find(p.key); if (who == null) continue; var was = from.players.FirstOrDefault(x => x.key == p.key)?.body; who.body.Set(Between(was ?? p.body, p.body, t));
            }
        }

        private void ApplyRide(RideState ride)
        {
            var rides = Game.State.rides;
            var index = rides.FindIndex(current => current.id == ride.id);
            if (index >= 0) rides[index] = ride.Copy();
        }

        private static Body Between(Body a, Body b, float t)
        {
            if (t >= 1f || (b.At - a.At).Length > 3f) return b.Copy(); var r = (t < .5f ? a : b).Copy(); r.At = P3.Between(a.At, b.At, t); var turn = b.yaw - a.yaw; r.yaw = a.yaw + (turn - 360f * MathF.Round(turn / 360f)) * t; if (a.on == b.on) r.along = a.along + (b.along - a.along) * t; return r;
        }

        public void Do(GorgeAct act, Action<GorgeReply> then) { if (!Ready || _down) { then?.Invoke(GorgeReply.No("no.link")); return; } var id = ++_ask; _asked[id] = then; _send("a" + _json.Write(new GorgeAsk { id = id, act = act })); }
        public List<GorgeEvent> Take() { var e = new List<GorgeEvent>(_news); _news.Clear(); return e; }
    }
}
