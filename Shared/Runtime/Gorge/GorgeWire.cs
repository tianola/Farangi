using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    // What travels between a host and its guests. A frame is one letter and then JSON:
    // from a guest h hello, i input, a act; from a host w welcome, s state, m moves, e events, r reply, b bye.

    /// <summary>Unity and the server read JSON with different tools, so each brings its own.</summary>
    public interface IGorgeJson { string Write<T>(T value); T Read<T>(string text); }

    [Serializable] public sealed class GorgeHello { public int version = GorgeWire.Version; public string farm, secret, name; }
    [Serializable] public sealed class GorgeAsk { public int id; public GorgeAct act; }
    [Serializable] public sealed class GorgeAnswer { public int id; public bool ok; public string key; }
    [Serializable] public sealed class GorgeWelcome { public string farm, me; public int most; }
    [Serializable] public sealed class GorgeWhole { public int tick; public List<string> here = new List<string>(); public GorgeState state; }
    [Serializable] public sealed class GorgeNews { public List<GorgeEvent> events = new List<GorgeEvent>(); }
    [Serializable] public sealed class GorgeBye { public string key; }
    [Serializable] public sealed class GorgeMover { public string key; public int ack; public Body body; public string arm; } // arm: the head of a tool that is held up, see GorgeSwing.Text

    /// <summary>Everything that changes without anybody doing something: bodies, cars, the hour, what turned.</summary>
    [Serializable]
    public sealed class GorgeMoves
    {
        public int tick; public float clock; public List<GorgeMover> players = new List<GorgeMover>(); public float[] cars; public int[] shifts, people; public bool other; public string of; public P3 at; public float yaw; public bool hunt; public P3 hunter; public float turned, hush; public List<FoeState> foes = new List<FoeState>(); public float[] grips, turning; public List<MoverState> movers = new List<MoverState>();
        public List<RideState> rides = new List<RideState>(); // a boat that lies at its jetty with nobody aboard is only told once a second

        public static GorgeMoves Of(GorgeGame game, int tick) => new GorgeMoves { tick = tick, clock = game.State.clock, players = game.Here.Select(p => new GorgeMover { key = p.key, ack = p.ack, body = p.body.Copy(), arm = p.body.holds ? p.body.arm.Text() : null }).ToList(), cars = game.State.cars.Select(c => c.at).ToArray(), rides = game.State.rides.Where(r => tick % 30 == 0 || !game.Lies(r)).Select(r => r.Copy()).ToList(), shifts = game.State.shifts.Select(s => s.now).ToArray(), people = game.State.people.Select(s => s.place).ToArray(), other = game.State.other.on, of = game.State.other.of, at = game.State.other.at, yaw = game.State.other.yaw, hunt = game.State.hunt.on, hunter = game.State.hunt.at, turned = game.State.hunt.yaw, hush = game.State.rave.hush, foes = game.State.foes.Select(f => f.Copy()).ToList(), grips = game.State.grips.Select(g => g.at).ToArray(), turning = game.State.grips.Select(g => g.speed).ToArray(), movers = game.State.movers.Select(m => m.Copy()).ToList() };
    }

    public static class GorgeWire
    {
        public const int Version = 12, LongestAsk = 4096, CodeLength = 8;
        private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // nothing that reads like something else

        /// <summary>A farm's code as a person may have typed it, or null when it cannot be one.</summary>
        public static string Code(string typed)
        {
            if (typed == null || typed.Length > 40) return null; var code = new string(typed.ToUpperInvariant().Where(c => c != ' ' && c != '-').ToArray()); return code.Length == CodeLength && code.All(c => Letters.IndexOf(c) >= 0) ? code : null;
        }
        public static string Code(byte[] dice) => new string(dice.Take(CodeLength).Select(b => Letters[b % Letters.Length]).ToArray()); // 32 letters, so every one is as likely
        public static string Shown(string code) => code == null || code.Length != CodeLength ? code : code.Substring(0, 4) + " " + code.Substring(4);
    }
}
