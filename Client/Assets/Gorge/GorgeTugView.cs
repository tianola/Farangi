using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What comes out of a foe while hands pull at it: a line from its chest to the hands, tight while they work and slack while they reach for more.</summary>
    public sealed class GorgeTugView
    {
        private const int Parts = 6; private sealed class Thread { public readonly List<Transform> Line = new List<Transform>(); public float Slack = 1f, Effort; }
        private readonly GorgeLook _look; private readonly Dictionary<string, Thread> _threads = new Dictionary<string, Thread>(); public GorgeTugView(GorgeLook look) { _look = look; }

        public static FoeState Foe(GorgeGame game, Body b) { var id = GorgeGame.TugOf(b); if (id != 0) foreach (var f in game.State.foes) if (f.id == id) return f; return null; }

        /// <summary>Where a hand is while it pulls: far in front when it reaches, at the ribs when it has pulled.</summary>
        public static Vector3 Hand(Body b, bool left)
        {
            float x = left ? b.lx : b.hx, y = left ? b.ly : b.hy; return GorgeReach.V(b.At) + Quaternion.Euler(0f, b.yaw, 0f) * new Vector3((left ? -.09f : .09f) + x * .08f, 1.0f + .10f * y, .42f + .20f * y);
        }

        /// <summary>Draws the line of one player and says how hard the body works: 1 leans back with all its weight, below 0 it is dragged along.</summary>
        public float Show(GorgeGame game, string key, Body b, float step)
        {
            var f = Foe(game, b); if (f == null) { if (_threads.TryGetValue(key, out var old)) { old.Effort = 0f; old.Slack = 1f; foreach (var o in old.Line) if (o != null && o.gameObject.activeSelf) o.gameObject.SetActive(false); } return 0f; }
            if (!_threads.TryGetValue(key, out var t)) { _threads[key] = t = new Thread(); for (var i = 0; i < Parts; i++) if (_look.Copy("boat/rope") is { } r) t.Line.Add(r.transform); }
            var holds = !b.loosed || b.left; var low = Mathf.Min(b.loosed ? 1f : b.hy, b.left ? b.ly : 1f); t.Effort = Mathf.MoveTowards(t.Effort, !holds ? .1f : f.speed < -.05f ? -.5f : Mathf.InverseLerp(1f, -.6f, low), step * 6f); t.Slack = Mathf.MoveTowards(t.Slack, holds ? 0f : 1f, step * 6f);
            var from = GorgeReach.V(f.at) + Vector3.up * 1.12f; var to = Hand(b, b.loosed && b.left); var toward = to - from; toward.y = 0f; from += toward.normalized * .16f; var sag = .05f + .22f * t.Slack; if (t.Line.Count < Parts) return t.Effort;
            for (var i = 0; i < Parts; i++) { var o = t.Line[i]; if (!o.gameObject.activeSelf) o.gameObject.SetActive(true); var a = At(i / (float)Parts); var way = At((i + 1f) / Parts) - a; o.position = a; if (way.sqrMagnitude > 1e-6f) o.rotation = Quaternion.LookRotation(way); o.localScale = new Vector3(.6f, .6f, way.magnitude); }
            return t.Effort; Vector3 At(float k) => Vector3.Lerp(from, to, k) + Vector3.down * (sag * 4f * k * (1f - k));
        }

        public void Clear() { foreach (var t in _threads.Values) foreach (var o in t.Line) if (o != null) Object.Destroy(o.gameObject); _threads.Clear(); }
    }
}
