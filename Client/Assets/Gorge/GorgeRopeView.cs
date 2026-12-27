using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Ropes that bend under whoever swings on them, and where the hands and the feet are on a rope or a wall ladder. A rope that is let go swings on by itself
    /// until it is still again; that is only for the eyes, the rules know a swing only while somebody hangs on it.
    /// </summary>
    public sealed class GorgeRopeView
    {
        private const float Ahead = .27f, Rest = .004f, Lets = .55f; // the rope before the line of the climb; metres that nobody sees; how soon an empty rope is still
        private sealed class Bend { public Mesh Mesh; public Vector3[] Still, Now; public Vector2 Out, Speed; public float At; public bool Moved; }
        private readonly GorgeLook _look; private readonly Dictionary<string, Bend> _bends = new Dictionary<string, Bend>(); private GorgeGame _of;
        public GorgeRopeView(GorgeLook look) { _look = look; }

        private static Vector3 Way(Climb c) { var way = new Vector3(c.Head.x - c.Foot.x, 0f, c.Head.z - c.Foot.z); return way.sqrMagnitude < .0001f ? Vector3.forward : way.normalized; }
        // Straight from the top to the hands. Below them it comes back to where it ends, because its end lies on the floor.
        private static float Share(float tall, float at, float height) => height >= at ? Mathf.Clamp01((tall - height) / Mathf.Max(.1f, tall - at)) : Mathf.Sin(Mathf.PI * .5f * Mathf.Clamp01(height / Mathf.Max(.1f, at)));

        private static Vector3 On(Climb c, Body b, float height, float side)
        {
            var way = Way(c); var across = Vector3.Cross(Vector3.up, way); var at = new Vector3(c.Foot.x, c.Foot.y + height, c.Foot.z) + way * Ahead + across * side; if (c.Kind != "rope") return at;
            var share = Share(c.Tall, b.along + GorgeCrag.Chest, Mathf.Min(height, c.Tall)); return at + new Vector3(b.sx, 0f, b.sz) * share + across * (.03f * Mathf.Sin((1f - height / c.Tall) * 9f));
        }
        private static float Rung(float height) => GorgeHaul.First + Mathf.Round((height - GorgeHaul.First) / GorgeHaul.Rung) * GorgeHaul.Rung;

        public static Vector3 Hand(Climb c, Body b, bool left)
        {
            var ladder = c.Kind != "rope"; var height = b.along + GorgeCrag.Chest + (b.slipping ? left ? .32f : .52f : (left ? b.ly : b.hy) * GorgeCrag.Span); if (ladder && (left ? b.gl : b.gr) > 0) height = Rung(height); return On(c, b, Mathf.Min(height, c.Tall + (ladder ? .85f : 0f)), ladder ? left ? -.17f : .17f : 0f);
        }

        /// <summary>On a rope the feet clasp it, one over the other. On a ladder each stands on the rung across from the hand that is up.</summary>
        public static Vector3 Foot(Climb c, Body b, bool left)
        {
            var step = Mathf.Clamp((left ? b.hy - b.ly : b.ly - b.hy) * .6f, -.3f, .3f); if (c.Kind == "rope") return On(c, b, Mathf.Max(.05f, b.along + .16f + step * .35f), left ? -.05f : .05f); return On(c, b, Mathf.Max(GorgeHaul.First, Rung(b.along + .12f + step * .5f)), left ? -.12f : .12f);
        }

        /// <summary>The hands of whoever holds the rope from above: close to the chest while it is taut, low and out while it is slack.</summary>
        public static Vector3 Holds(Body b, bool left) { var taut = b.gr == 1; return GorgeReach.V(b.At) + Quaternion.Euler(0f, b.yaw, 0f) * new Vector3(left ? -.03f : .05f, taut ? 1.02f : .86f, (taut ? .26f : .36f) + (left ? .17f : 0f)); }

        // From the top of the rope to the hands of whoever holds it.
        private readonly Dictionary<string, GameObject> _held = new Dictionary<string, GameObject>();
        private void Lines(GorgeGame game, string me, Body mine)
        {
            foreach (var p in game.State.players)
            {
                var c = p.here && p.body.mode == Mode.Walk ? game.Place.Climb(p.holding) : null; _held.TryGetValue(p.key, out var line); if (c == null) { if (line != null && line.activeSelf) line.SetActive(false); continue; }
                if (line == null && (_held[p.key] = line = _look.Copy("lift/rope")) == null) continue; if (!line.activeSelf) line.SetActive(true); var hand = Holds(p.key == me && mine != null ? mine : p.body, false); var top = new Vector3(c.Foot.x, c.Head.y + .1f, c.Foot.z) + Way(c) * Ahead; var way = top - hand; line.transform.SetPositionAndRotation(hand, Quaternion.FromToRotation(Vector3.up, way)); line.transform.localScale = new Vector3(1f, way.magnitude, 1f);
            }
        }

        public void Show(GorgeGame game, Vector3 eye, string me, Body mine, float step)
        {
            if (_of != game) { Clear(); _of = game; } Lines(game, me, mine);
            foreach (var c in game.Place.Climbs)
            {
                if (c.Kind != "rope" || !game.Ground.There(c.Shift, c.Variant)) continue; Body on = null; foreach (var p in game.State.players) { if (!p.here) continue; var b = p.key == me && mine != null ? mine : p.body; if (b.mode == Mode.Climb && b.on == c.Id && (on == null || Mathf.Abs(b.sx) + Mathf.Abs(b.sz) > Mathf.Abs(on.sx) + Mathf.Abs(on.sz))) on = b; }
                _bends.TryGetValue(c.Id, out var bend); if (bend == null && on == null) continue; if (bend == null && (bend = Take(c)) == null) continue;
                if (on != null) { bend.Out = new Vector2(on.sx, on.sz); bend.Speed = new Vector2(on.vx, on.vz); bend.At = on.along + GorgeCrag.Chest; }
                else if (bend.Moved) { var left = Mathf.Min(step, .1f); while (left > 0f) { var s = Mathf.Min(left, .02f); left -= s; bend.Speed += (bend.Out * (-9.8f / Mathf.Max(1f, c.Tall - bend.At)) - bend.Speed * Lets) * s; bend.Out += bend.Speed * s; } if (bend.Out.magnitude + bend.Speed.magnitude * .3f < .015f) bend.Out = bend.Speed = Vector2.zero; }
                var still = bend.Out.sqrMagnitude < Rest * Rest; if (still && !bend.Moved || (new Vector3(c.Foot.x, eye.y, c.Foot.z) - eye).sqrMagnitude > 90f * 90f) continue; bend.Moved = !still || bend.Speed.sqrMagnitude > 0f;
                for (var i = 0; i < bend.Still.Length; i++) { var v = bend.Still[i]; var share = still ? 0f : Share(c.Tall, bend.At, v.y - c.Foot.y); v.x += bend.Out.x * share; v.z += bend.Out.y * share; bend.Now[i] = v; } bend.Mesh.vertices = bend.Now; bend.Mesh.RecalculateBounds();
            }
        }

        // The mesh of the scene stays as it is. This rope gets one of its own as soon as somebody hangs on it.
        private Bend Take(Climb c) { var part = _look.Part("climb/" + c.Id); if (part == null || !part.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null || !filter.sharedMesh.isReadable) return null; var mesh = filter.mesh; mesh.MarkDynamic(); var still = mesh.vertices; return _bends[c.Id] = new Bend { Mesh = mesh, Still = still, Now = new Vector3[still.Length], At = 1f }; }

        public void Clear() { foreach (var b in _bends.Values) if (b.Mesh != null) { b.Mesh.vertices = b.Still; b.Mesh.RecalculateBounds(); } _bends.Clear(); foreach (var o in _held.Values) if (o != null) Object.Destroy(o); _held.Clear(); }
    }
}
