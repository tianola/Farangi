using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The rocks of the map as something to look at: a face with a relief, and on it the holds as the rules place them. Everything comes out of the rules
    /// while playing, so a level only writes the rock. What is loose trembles under a hand and falls, what is wet dries when it is rubbed.
    /// </summary>
    public sealed class GorgeCragView
    {
        private const float Near = 45f, Far = 60f, Step = .22f, Crumb = .22f;
        private sealed class Face { public Crag Crag; public GameObject Root; public Mesh Mesh; public Transform[] Holds; public Vector3[] Rest; public float[] Fallen; public bool[] Dry; public bool[] Shakes; }
        private readonly GorgeLook _look; private readonly Dictionary<string, Face> _faces = new Dictionary<string, Face>(); private readonly List<(Transform what, float speed, float until)> _dust = new List<(Transform, float, float)>(); private float _dusts; private GorgeGame _of;
        public GorgeCragView(GorgeLook look) { _look = look; }

        public static Vector3 On(Crag c, float x, float y, float off) => GorgeReach.V(c.On(x, y, off));
        private static Quaternion Out(Crag c) => Quaternion.Euler(0f, c.Yaw + 180f, 0f);

        // How deep the rock lies behind the plane of the holds. Around a hold it comes forward.
        private static float Relief(Crag c, float x, float y)
        {
            float a = x + c.Foot.x * .37f + c.Foot.z * .21f, b = y + c.Foot.y * .13f; var d = .02f + .22f * Mathf.PerlinNoise(a * .9f + 31f, b * .7f + 17f) + .08f * Mathf.PerlinNoise(a * 3.1f + 5f, b * 2.3f + 9f); foreach (var h in c.Holds) { var r = (h.X - x) * (h.X - x) + (h.Y - y) * (h.Y - y); if (r < .2f) d = Mathf.Lerp(.03f, d, Mathf.SmoothStep(0f, 1f, r / .2f)); }
            var side = Mathf.Max(0f, Mathf.Abs(x) - c.Wide * .5f); return d + side * .9f + Mathf.Max(0f, y - c.Tall + .3f) * .25f;
        }

        private Mesh Skin(Crag c)
        {
            int nx = Mathf.CeilToInt((c.Wide + 1.2f) / Step) + 1, ny = Mathf.CeilToInt((c.Tall + .3f) / Step) + 1; var p = new Vector3[nx * ny]; var n = new Vector3[nx * ny]; var colours = new Color32[nx * ny]; var u = new Vector2[nx * ny]; var e = new Vector2[nx * ny]; var t = new List<int>(); float X(int i) => Mathf.Lerp(-c.Wide * .5f - .6f, c.Wide * .5f + .6f, i / (nx - 1f)); float Y(int j) => Mathf.Lerp(-.3f, c.Tall, j / (ny - 1f));
            for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++)
            {
                float x = X(i), y = Y(j); var k = i * ny + j; var d = Relief(c, x, y); p[k] = On(c, x, y, -d); float sx = (Relief(c, x + .08f, y) - Relief(c, x - .08f, y)) / .16f, sy = (Relief(c, x, y + .08f) - Relief(c, x, y - .08f)) / .16f; n[k] = (On(c, sx, sy, 1f) - On(c, 0f, 0f, 0f)).normalized;
                u[k] = new Vector2(x, y); e[k] = new Vector2(.5f, 0f); colours[k] = new Color32(0, (byte)Mathf.Clamp(235f - d * 420f, 90f, 235f), 128, (byte)Mathf.Clamp(n[k].y * 160f + 20f, 0f, 150f)); if (i == 0 || j == 0) continue; int a = k - ny - 1, b = k - ny, w = k - 1; t.Add(a); t.Add(b); t.Add(k); t.Add(a); t.Add(k); t.Add(w);
            }
            if (Vector3.Dot(Vector3.Cross(p[t[1]] - p[t[0]], p[t[2]] - p[t[0]]), n[t[0]]) < 0f) for (var i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); var m = new Mesh { name = "Rock " + c.Id }; m.vertices = p; m.normals = n; m.colors32 = colours; m.uv = u; m.uv2 = e; m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        private Face Build(Crag c)
        {
            var f = new Face { Crag = c, Root = new GameObject("Rock " + c.Id), Holds = new Transform[c.Holds.Length], Rest = new Vector3[c.Holds.Length], Fallen = new float[c.Holds.Length], Dry = new bool[c.Holds.Length], Shakes = new bool[c.Holds.Length] }; f.Root.transform.SetParent(_look.transform, false);
            if (c.Look == "rock" && _look.Copy("crag/face") is { } stuff)
            {
                f.Mesh = Skin(c); var o = new GameObject("Face"); o.layer = stuff.layer; o.transform.SetParent(f.Root.transform, false); o.AddComponent<MeshFilter>().sharedMesh = f.Mesh; o.AddComponent<MeshRenderer>().sharedMaterial = stuff.GetComponentInChildren<MeshRenderer>(true).sharedMaterial; o.AddComponent<MeshCollider>().sharedMesh = f.Mesh; Object.Destroy(stuff);
            }
            for (var i = 0; i < c.Holds.Length; i++) Place(f, i, c.Holds[i].Kind); return f;
        }

        private void Place(Face f, int i, string kind)
        {
            if (f.Holds[i] != null) Object.Destroy(f.Holds[i].gameObject); if (!(_look.Copy("crag/" + kind) is { } o)) return; o.SetActive(true); var h = f.Crag.Holds[i]; var turn = Mathf.Repeat(i * 2.399f, 1f); o.transform.SetParent(f.Root.transform, true); f.Rest[i] = On(f.Crag, h.X, h.Y, -.01f);
            o.transform.SetPositionAndRotation(f.Rest[i], Out(f.Crag) * Quaternion.Euler(0f, 0f, (turn - .5f) * (kind == Hold.Edge ? 8f : 26f))); o.transform.localScale = Vector3.one * (.9f + .25f * turn); f.Holds[i] = o.transform;
        }

        /// <summary>Where a hand is: on its hold, or in the air before the rock on the way to one.</summary>
        public static Vector3 Hand(Crag c, Body b, bool left)
        {
            var held = left ? b.gl : b.gr; if (held > 0 && held <= c.Holds.Length) return On(c, c.Holds[held - 1].X + (b.gl == b.gr ? left ? -.06f : .06f : 0f), c.Holds[held - 1].Y + .03f, .07f); var (x, y, _) = c.Of(b.At); return On(c, x + (left ? b.lx : b.hx) * GorgeCrag.Span, y + GorgeCrag.Chest + (left ? b.ly : b.hy) * GorgeCrag.Span, .11f);
        }

        /// <summary>Where a foot finds something to stand on: a hold at knee height, or else the bare rock under the hip.</summary>
        public static Vector3 Foot(Crag c, Body b, bool left)
        {
            var (x, y, _) = c.Of(b.At); float side = left ? -.17f : .17f, wx = x + side, wy = y + (left == (b.gl > 0 && (b.gr == 0 || c.Holds[b.gl - 1].Y > c.Holds[b.gr - 1].Y)) ? .10f : .24f), best = .3f, fx = wx, fy = wy;
            for (var i = 0; i < c.Holds.Length; i++) { if ((b.gone & 1L << i) != 0 || i == b.gr - 1 || i == b.gl - 1) continue; var h = c.Holds[i]; if ((h.X - x) * side < -.01f) continue; var d = Mathf.Sqrt((h.X - wx) * (h.X - wx) + (h.Y - wy) * (h.Y - wy)); if (d < best) { best = d; fx = h.X; fy = h.Y + .05f; } }
            return On(c, fx, fy, .05f);
        }

        public void Show(GorgeGame game, Vector3 eye, string me, Body mine, float step)
        {
            if (_of != game) { Clear(); _of = game; }
            foreach (var c in game.Place.Crags)
            {
                var far = (GorgeReach.V(c.Foot) + Vector3.up * c.Tall * .5f - eye).magnitude; var there = game.Ground.There(c.Shift, c.Variant); if (!_faces.TryGetValue(c.Id, out var f)) { if (far > Near || !there) continue; _faces[c.Id] = f = Build(c); } var on = there && far < Far; if (f.Root.activeSelf != on) f.Root.SetActive(on); if (!on) continue;
                long gone = 0, dry = 0; for (var i = 0; i < f.Shakes.Length; i++) f.Shakes[i] = false;
                foreach (var p in game.State.players) { if (!p.here) continue; var b = p.key == me && mine != null ? mine : p.body; if (b.on != c.Id && b.mode != Mode.Air) continue; if (b.mode != Mode.Crag && b.mode != Mode.Air) continue; if (b.mode == Mode.Air && P3.Flat(b.At, c.Foot) > c.Wide + 1f) continue; gone |= b.gone; dry |= b.dry; if (b.mode != Mode.Crag) continue; if (b.gr > 0 && b.slid > .12f) f.Shakes[b.gr - 1] = true; if (b.gl > 0 && b.along > .12f) f.Shakes[b.gl - 1] = true; }
                for (var i = 0; i < f.Holds.Length; i++)
                {
                    var kind = c.Holds[i].Kind; if (kind == Hold.Wet) { var d = (dry & 1L << i) != 0; if (d != f.Dry[i]) { f.Dry[i] = d; Place(f, i, d ? Hold.Firm : Hold.Wet); } continue; }
                    if (kind != Hold.Loose || !(f.Holds[i] is { } o)) continue; var falls = (gone & 1L << i) != 0; if (!falls) { if (f.Fallen[i] > 0f) { f.Fallen[i] = 0f; o.gameObject.SetActive(true); } o.position = f.Rest[i]; if (f.Shakes[i]) { o.position += Random.insideUnitSphere * .009f; _dusts += step; if (_dusts > Crumb) { _dusts = 0f; Dust(f.Rest[i]); } } continue; }
                    if (f.Fallen[i] <= 0f) for (var k = 0; k < 4; k++) Dust(f.Rest[i]); f.Fallen[i] += step; var t = f.Fallen[i]; if (t > 2.5f) { if (o.gameObject.activeSelf) o.gameObject.SetActive(false); continue; } o.position = f.Rest[i] + Out(c) * Vector3.forward * (.7f * t) + Vector3.down * (4.9f * t * t); o.Rotate(new Vector3(260f, 90f, 0f) * step, Space.Self);
                }
            }
            for (var i = _dust.Count - 1; i >= 0; i--) { var (what, speed, until) = _dust[i]; if (what == null || Time.time > until) { if (what != null) Object.Destroy(what.gameObject); _dust.RemoveAt(i); continue; } speed += 9.8f * step; what.position += Vector3.down * (speed * step); _dust[i] = (what, speed, until); }
        }

        private void Dust(Vector3 at) { if (_dust.Count > 24 || !(_look.Copy("crag/crumb") is { } o)) return; o.SetActive(true); o.transform.position = at + Random.insideUnitSphere * .1f; o.transform.localScale = Vector3.one * Random.Range(.5f, 1.3f); _dust.Add((o.transform, Random.Range(0f, .6f), Time.time + 1.6f)); }

        public void Clear() { foreach (var f in _faces.Values) { if (f.Root != null) Object.Destroy(f.Root); if (f.Mesh != null) Object.Destroy(f.Mesh); } _faces.Clear(); foreach (var d in _dust) if (d.what != null) Object.Destroy(d.what.gameObject); _dust.Clear(); }
    }
}
