using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>A body of a foe's own. GorgeRigs puts it where the rules say and turns it; the body does the rest.</summary>
    public interface IGorgeFoeBody
    {
        Transform transform { get; }
        /// <param name="beat">0 to 1 within a beat of the fight.</param>
        void Show(FoeState f, float beat, float step);
    }

    /// <summary>
    /// What the rules move and no single level owns: handles, gates and whoever fights. A level that has its own drawing of a handle names it
    /// grip/ and its id, with the moving piece as the first child; without one it gets the plain handle of its kind.
    /// </summary>
    public sealed class GorgeRigs
    {
        private readonly GorgeLook _look; private readonly Dictionary<string, Transform> _grips = new Dictionary<string, Transform>(); private readonly Dictionary<int, Transform> _foes = new Dictionary<int, Transform>(); private readonly List<int> _gone = new List<int>(); private readonly HashSet<string> _gates = new HashSet<string>();
        public GorgeRigs(GorgeLook look) { _look = look; }

        /// <summary>
        /// Who has a body of its own, by FoeState.kind. The material is the dark figure's, for its shader. Whoever is not here,
        /// or gets null, stays the dark figure.
        /// </summary>
        public static readonly Dictionary<string, System.Func<Material, IGorgeFoeBody>> Bodies = new Dictionary<string, System.Func<Material, IGorgeFoeBody>>
        {
            { GorgeGame.Thief, like => GorgeCastBody.Make("gatherer", like) },
            { GorgeGame.Hand, like => GorgeCastBody.Make("hands", like) }
        };

        /// <summary>Another farm, or other parts: everything is looked up again.</summary>
        public void Clear() { foreach (var g in _grips) if (g.Value != null && _look.Part("grip/" + g.Key) != g.Value.gameObject) Object.Destroy(g.Value.gameObject); _grips.Clear(); foreach (var f in _foes.Values) if (f != null) Object.Destroy(f.gameObject); _foes.Clear(); _gates.Clear(); foreach (var id in _look.Known) if (id.StartsWith("shift/gate.")) _gates.Add(id.Substring(6, id.Length - 8)); }

        public void Show(GorgeGame game, string me, Vector3 near, float step)
        {
            foreach (var g in game.Place.Grips)
            {
                if (g.Hands == 0) continue; // the cable itself
                var at = GorgeReach.V(game.GripAt(g)); _grips.TryGetValue(g.Id, out var o); if ((at - near).sqrMagnitude > 90f * 90f) { if (o != null && o.gameObject.activeSelf) o.gameObject.SetActive(false); continue; }
                if (o == null) { var own = _look.Part("grip/" + g.Id); if (own == null) own = _look.Copy("grip/" + g.Kind); if (own == null) continue; _grips[g.Id] = o = own.transform; } if (!o.gameObject.activeSelf) o.gameObject.SetActive(true);
                o.SetPositionAndRotation(at, GorgeReach.Turn(g)); var s = game.GripOf(g.Id); if (s != null && o.childCount > 0) GorgeReach.Set(o.GetChild(0), g, s.at);
            }
            foreach (var gate in _gates) { var open = game.Ground.There(gate, 1) ? 1 : 0; for (var v = 0; v < 2; v++) if (_look.Part(_look.Of(_look.Of("shift/", gate), v == 0 ? "/0" : "/1")) is { } o && o.activeSelf != (v == open)) o.SetActive(v == open); }
            Foes(game, me, step);
        }

        private Transform Body(string kind)
        {
            var plain = _look.Copy("foe"); if (plain == null) return null;
            if (Bodies.TryGetValue(kind, out var make) && make(GorgeCastBody.Cloth(plain)) is { } own) { Object.Destroy(plain); own.transform.SetParent(_look.transform, false); return own.transform; }
            plain.SetActive(true); if (kind == GorgeGame.Giant) plain.transform.localScale *= 2.4f; return plain.transform;
        }

        // Whoever comes stands where the rules say: in its own body if Bodies has one, otherwise as a dark figure.
        private void Foes(GorgeGame game, string me, float step)
        {
            foreach (var f in game.State.foes)
            {
                if (f.act == "gone" || f.ghost && f.of != me) continue; var at = GorgeReach.V(f.at);
                if (!_foes.TryGetValue(f.id, out var o)) { o = Body(f.kind); if (o == null) return; _foes[f.id] = o; o.position = at; }
                var body = o.GetComponent<IGorgeFoeBody>(); var tip = body == null && f.act == "dizzy" ? 14f : 0f;
                o.position = (at - o.position).sqrMagnitude > 9f ? at : Vector3.Lerp(o.position, at, 1f - Mathf.Exp(-18f * step)); o.rotation = Quaternion.Slerp(o.rotation, Quaternion.Euler(tip, f.yaw, 0f), 1f - Mathf.Exp(-12f * step));
                body?.Show(f, game.BeatOf(f), step);
            }
            _gone.Clear(); foreach (var k in _foes) { var here = false; foreach (var f in game.State.foes) if (f.id == k.Key && f.act != "gone") here = true; if (!here) _gone.Add(k.Key); } foreach (var id in _gone) { Object.Destroy(_foes[id].gameObject); _foes.Remove(id); }
        }
    }
}
