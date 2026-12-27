using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// What foes have with them and what goes from them to a player: the rope of the one who ties, the noose of the one who was never paid, the cage of the porter
    /// and what lies about when he is down, and the giant, whose joints the rules know.
    /// </summary>
    public sealed class GorgeFoeParts
    {
        private const int Parts = 7; private const float Far = 90f;
        private sealed class Rope { public readonly List<Transform> Line = new List<Transform>(); public Transform Loop; public float Slack = .5f; public bool Used; }
        private sealed class Porter { public Transform Cage; public readonly Transform[] Loads = new Transform[GorgeGame.CageHolds]; public Vector3 At; public Quaternion Turn; public float Tilt; }
        private sealed class Titan { public Transform Upper, Lower, Fist, Chest, Head, Hips, Other, OtherLow, OtherFist, Elbow, Lever, Cone; public readonly Transform[] Legs = new Transform[4], Feet = new Transform[2]; public readonly Vector3[] Now = new Vector3[5]; public Vector3 At; public Quaternion Turn; public bool Begun; }
        private readonly GorgeLook _look; private readonly Dictionary<int, Rope> _ropes = new Dictionary<int, Rope>(); private readonly Dictionary<int, Porter> _porters = new Dictionary<int, Porter>(); private readonly Dictionary<int, Titan> _titans = new Dictionary<int, Titan>(); private readonly List<Transform> _heaps = new List<Transform>(); private readonly List<int> _gone = new List<int>();
        public GorgeFoeParts(GorgeLook look) { _look = look; }

        private Transform Copy(string id) { var o = _look.Copy(id); if (o == null) return null; o.SetActive(true); return o.transform; }
        private static void Lit(Transform o, bool on) { if (o != null && o.gameObject.activeSelf != on) o.gameObject.SetActive(on); }
        private static bool Here(FoeState f) => f.act != "gone";

        public void Show(GorgeGame game, string me, Body mine, Vector3 eye, float step)
        {
            foreach (var r in _ropes.Values) r.Used = false; var near = 1f - Mathf.Exp(-18f * step); var turns = 1f - Mathf.Exp(-12f * step);
            foreach (var f in game.State.foes)
            {
                if (!Here(f) || (GorgeReach.V(f.at) - eye).sqrMagnitude > Far * Far) continue;
                if (f.kind == GorgeGame.Tied) { if (game.Find(f.of) is { } p && p.here && game.Roped(p)) Waist(f, p.key == me && mine != null ? mine : p.body, step); }
                else if (f.kind == GorgeGame.Unpaid) Noose(game, f, me, mine, step);
                else if (f.kind == GorgeGame.Loaded) Cage(game, f, near, turns, step);
                else if (f.kind == GorgeGame.Giant) Stand(game, f, near, turns);
            }
            foreach (var r in _ropes.Values) if (!r.Used) { foreach (var o in r.Line) Lit(o, false); Lit(r.Loop, false); }
            Sweep(game, _porters, p => { if (p.Cage != null) Object.Destroy(p.Cage.gameObject); }); Sweep(game, _titans, Tear); Sweep(game, _ropes, Untie); Heaps(game, eye);
        }

        private void Sweep<T>(GorgeGame game, Dictionary<int, T> of, System.Action<T> away)
        {
            if (of.Count == 0) return; _gone.Clear(); foreach (var k in of.Keys) { var here = false; foreach (var f in game.State.foes) if (f.id == k && Here(f)) here = true; if (!here) _gone.Add(k); } foreach (var id in _gone) { away(of[id]); of.Remove(id); }
        }

        // ---- ropes ----

        private Rope Take(int id) { if (!_ropes.TryGetValue(id, out var r)) { _ropes[id] = r = new Rope { Loop = Copy("foe/loop") }; for (var i = 0; i < Parts; i++) if (Copy("boat/rope") is { } o) r.Line.Add(o); } r.Used = true; return r; }
        private static void Draw(Rope r, Vector3 from, Vector3 to, float slack, float step)
        {
            r.Slack = Mathf.MoveTowards(r.Slack, slack, step * 2.5f); if (r.Line.Count < Parts) return; var sag = r.Slack * .8f; Vector3 At(float k) => Vector3.Lerp(from, to, k) + Vector3.down * (sag * 4f * k * (1f - k));
            for (var i = 0; i < Parts; i++) { var o = r.Line[i]; Lit(o, true); var a = At(i / (float)Parts); var way = At((i + 1f) / Parts) - a; o.position = a; if (way.sqrMagnitude > 1e-6f) o.rotation = Quaternion.LookRotation(way); o.localScale = new Vector3(1f, 1f, way.magnitude); }
        }
        private static Vector3 Hands(FoeState f) => GorgeReach.V(f.at) + Quaternion.Euler(0f, f.yaw, 0f) * new Vector3(0f, 1.05f, .34f);

        // Around the waist, and from there to the hands that will not let go.
        private void Waist(FoeState f, Body b, float step)
        {
            var r = Take(f.id); var waist = GorgeReach.V(b.At) + Vector3.up * .92f; var hands = Hands(f); Lit(r.Loop, true); r.Loop.SetPositionAndRotation(waist, Quaternion.Euler(4f, b.yaw, 3f)); r.Loop.localScale = new Vector3(.42f, .42f, .36f);
            var way = hands - waist; way.y = 0f; var far = way.magnitude; Draw(r, hands, waist + (far > .01f ? way / far * .19f : Vector3.zero), 1f - Mathf.InverseLerp(1f, GorgeGame.Taut, far), step);
        }

        // It turns over his head while he aims, closes around a wrist, and can end up around something that stands.
        private void Noose(GorgeGame game, FoeState f, string me, Body mine, float step)
        {
            var aims = f.act == "wind"; if (!aims && f.act != "noose" && f.act != "beam" && f.act != "miss") return; var r = Take(f.id); var hands = Hands(f); Lit(r.Loop, true); Vector3 end; float size;
            if (aims) { var w = f.time * 9f; end = GorgeReach.V(f.at) + new Vector3(Mathf.Sin(w) * .35f, 2.25f, Mathf.Cos(w) * .35f); size = .8f; } else if (f.act == "miss") { end = GorgeReach.V(f.at) + Quaternion.Euler(0f, f.yaw, 0f) * new Vector3(.3f, .06f, 3f); size = .8f; } else if (f.act == "beam") { end = GorgeReach.V(f.to) + Vector3.up * 1f; size = .7f; }
            else { if (game.Find(f.of) is not { } p) return; var b = p.key == me && mine != null ? mine : p.body; end = GorgeReach.V(b.At) + Quaternion.Euler(0f, b.yaw, 0f) * new Vector3(.24f, 1.02f, .3f); size = .16f; }
            r.Loop.SetPositionAndRotation(end, aims || f.act == "miss" ? Quaternion.Euler(6f, f.time * 500f, 0f) : Quaternion.LookRotation(end - hands) * Quaternion.Euler(70f, 0f, 0f)); r.Loop.localScale = new Vector3(size, Mathf.Max(.3f, size), size); Draw(r, hands, end, aims ? .25f : f.act == "miss" ? .5f : .06f + .1f * Mathf.Abs(Mathf.Sin(f.time * Mathf.PI / GorgeGame.ShiftBeat)), step);
        }

        // ---- the porter ----

        private void Cage(GorgeGame game, FoeState f, float near, float turns, float step)
        {
            var at = GorgeReach.V(f.at); var turn = Quaternion.Euler(0f, f.yaw, 0f); if (!_porters.TryGetValue(f.id, out var p)) { _porters[f.id] = p = new Porter { Cage = Copy("foe/cage"), At = at, Turn = turn }; if (p.Cage != null) for (var i = 0; i < p.Loads.Length; i++) if (_look.Copy("foe/load" + i) is { } o) { p.Loads[i] = o.transform; o.transform.SetParent(p.Cage, false); } } if (p.Cage == null) return;
            var walks = (at - p.At).sqrMagnitude > 1e-5f; p.At = (at - p.At).sqrMagnitude > 9f ? at : Vector3.Lerp(p.At, at, near); p.Turn = Quaternion.Slerp(p.Turn, turn, turns); p.Tilt = Mathf.Lerp(p.Tilt, f.lean * 26f, 1f - Mathf.Exp(-5f * step)); var sways = walks ? Mathf.Sin(Time.time * 3.4f) * 2.2f : Mathf.Sin(Time.time * 1.1f) * .6f; p.Cage.SetPositionAndRotation(p.At, p.Turn * Quaternion.Euler(0f, 0f, p.Tilt + sways));
            var many = 0; foreach (var _ in game.Cage()) many++; for (var i = 0; i < p.Loads.Length; i++) Lit(p.Loads[i], i < many);
        }
        private void Heaps(GorgeGame game, Vector3 eye)
        {
            var on = game.Cluttered; if (!on) { foreach (var h in _heaps) Lit(h, false); return; } var ends = game.RoadEnds; while (_heaps.Count < ends.Count) { if (Copy("foe/heap") is not { } h) return; var e = ends[_heaps.Count]; h.SetPositionAndRotation(GorgeReach.V(e) + Quaternion.Euler(0f, _heaps.Count * 77f, 0f) * new Vector3(0f, 0f, 1.5f), Quaternion.Euler(0f, _heaps.Count * 131f, 0f)); _heaps.Add(h); } foreach (var h in _heaps) Lit(h, (h.position - eye).sqrMagnitude < Far * Far);
        }

        // ---- the giant ----

        private static void Limb(Transform o, Vector3 a, Vector3 b, float thick) { var way = b - a; if (o == null || way.sqrMagnitude < 1e-6f) return; o.SetPositionAndRotation(a, Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > .97f ? Vector3.forward : Vector3.up)); o.localScale = new Vector3(thick, thick, way.magnitude); }

        private void Stand(GorgeGame game, FoeState f, float near, float turns)
        {
            if (!_titans.TryGetValue(f.id, out var t)) { _titans[f.id] = t = new Titan { Upper = Copy("giant/limb"), Lower = Copy("giant/limb"), Fist = Copy("giant/fist"), Chest = Copy("giant/chest"), Head = Copy("giant/head"), Hips = Copy("giant/hips"), Other = Copy("giant/limb"), OtherLow = Copy("giant/limb"), OtherFist = Copy("giant/fist"), Elbow = Copy("giant/elbow"), Lever = Copy("giant/lever"), Cone = Copy("giant/cone") }; for (var i = 0; i < 4; i++) t.Legs[i] = Copy("giant/limb"); for (var i = 0; i < 2; i++) t.Feet[i] = Copy("giant/foot"); } if (t.Chest == null || t.Fist == null) return;
            var pose = game.PoseOf(f); var turn = Quaternion.Euler(0f, f.yaw, 0f); var at = GorgeReach.V(f.at); if (!t.Begun) { near = turns = 1f; t.Begun = true; } t.At = Vector3.Lerp(t.At, at, near); t.Turn = Quaternion.Slerp(t.Turn, turn, turns); Set(0, pose.Fist); Set(1, pose.Elbow); Set(2, pose.Shoulder); Set(3, pose.Chest); Set(4, pose.Knees); void Set(int i, P3 to) => t.Now[i] = Vector3.Lerp(t.Now[i], GorgeReach.V(to), near);
            Vector3 fist = t.Now[0], elbow = t.Now[1], shoulder = t.Now[2], chest = t.Now[3], knees = t.Now[4]; var hips = Vector3.Lerp(knees, chest, .42f) - t.Turn * Vector3.forward * .4f; var up = (chest - hips).normalized; var ahead = Vector3.ProjectOnPlane(t.Turn * Vector3.forward, up).normalized; if (ahead.sqrMagnitude < .5f) ahead = t.Turn * Vector3.forward; var trunk = Quaternion.LookRotation(ahead, up); var right = t.Turn * Vector3.right;
            t.Chest.SetPositionAndRotation(chest, trunk); var nods = f.act == "dizzy" ? Mathf.Sin(Time.time * 4f) * 16f : f.act == "sleep" || f.act == "fall" ? 34f : 0f; if (t.Head != null) t.Head.SetPositionAndRotation(chest + up * .84f, trunk * Quaternion.Euler(nods, nods * .5f, 0f)); if (t.Hips != null) t.Hips.SetPositionAndRotation(hips, trunk);
            Limb(t.Upper, shoulder, elbow, 1f); Limb(t.Lower, elbow, fist, .9f); var reach = fist - elbow; t.Fist.SetPositionAndRotation(fist, reach.sqrMagnitude > .01f ? Quaternion.LookRotation(reach, Mathf.Abs(reach.normalized.y) > .97f ? t.Turn * Vector3.forward : Vector3.up) : t.Turn);
            var side = chest - right * .98f + up * .5f; var bow = side - right * .35f + Vector3.down * Mathf.Min(1.25f, Mathf.Max(.1f, side.y - t.At.y - .5f)); var hand = bow + t.Turn * new Vector3(.1f, -Mathf.Min(1.1f, Mathf.Max(0f, bow.y - t.At.y - .4f)), .45f); Limb(t.Other, side, bow, 1f); Limb(t.OtherLow, bow, hand, .9f); if (t.OtherFist != null) t.OtherFist.SetPositionAndRotation(hand, t.Turn * Quaternion.Euler(70f, 0f, 0f));
            for (var i = 0; i < 2; i++) { var s = i == 0 ? -.45f : .45f; var hip = hips + right * s; var knee = knees + right * s * 1.15f; var foot = t.At + right * s * 1.3f + t.Turn * Vector3.back * .1f; Limb(t.Legs[i * 2], hip, knee, 1.1f); Limb(t.Legs[i * 2 + 1], knee, foot + Vector3.up * .1f, 1f); if (t.Feet[i] != null) t.Feet[i].SetPositionAndRotation(foot, t.Turn); }
            var which = Mathf.RoundToInt(f.speed); float Out(int n) => which == n ? f.pull : 0f; Lit(t.Elbow, !GorgeGame.Unscrewed(f, 0)); Lit(t.Lever, !GorgeGame.Unscrewed(f, 1)); Lit(t.Cone, !GorgeGame.Unscrewed(f, 2)); if (t.Elbow != null) t.Elbow.SetPositionAndRotation(elbow + right * (.18f + .16f * Out(0)), t.Turn * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, -360f * GorgeGame.CrankTurns * Out(0)));
            if (t.Lever != null) t.Lever.SetPositionAndRotation(shoulder + up * .16f, trunk * Quaternion.Euler(-35f + 80f * Out(1), 0f, 0f)); if (t.Cone != null) t.Cone.SetPositionAndRotation(chest + ahead * (.5f + .4f * Out(2)), trunk);
        }

        private static void Tear(Titan t) { foreach (var o in new[] { t.Upper, t.Lower, t.Fist, t.Chest, t.Head, t.Hips, t.Other, t.OtherLow, t.OtherFist, t.Elbow, t.Lever, t.Cone, t.Legs[0], t.Legs[1], t.Legs[2], t.Legs[3], t.Feet[0], t.Feet[1] }) if (o != null) Object.Destroy(o.gameObject); }
        private static void Untie(Rope r) { foreach (var o in r.Line) if (o != null) Object.Destroy(o.gameObject); if (r.Loop != null) Object.Destroy(r.Loop.gameObject); }
        public void Clear() { foreach (var r in _ropes.Values) Untie(r); _ropes.Clear(); foreach (var p in _porters.Values) if (p.Cage != null) Object.Destroy(p.Cage.gameObject); _porters.Clear(); foreach (var t in _titans.Values) Tear(t); _titans.Clear(); foreach (var h in _heaps) if (h != null) Object.Destroy(h.gameObject); _heaps.Clear(); }
    }

    /// <summary>For a foe whose picture is put together elsewhere: GorgeRigs moves nothing that can be seen.</summary>
    public sealed class GorgeBareBody : MonoBehaviour, IGorgeFoeBody
    {
        public static GorgeBareBody Make() => new GameObject("bare").AddComponent<GorgeBareBody>();
        public void Show(FoeState f, float beat, float step) { }
    }
}
