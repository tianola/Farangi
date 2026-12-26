using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeStride: walks, runs, turns back and stops, seen from the side on every frame, and measures the feet: how far a planted one slides and how long nobody touches the ground.</summary>
    public sealed partial class GorgePlayer
    {
        private const int StrideWide = 300, StrideTall = 300;

        private IEnumerator Strides()
        {
            State.Flag("on.moon"); State.clock = 720f; yield return new WaitForSecondsRealtime(3f);
            var from = Me.body.At; var way = 0f; var best = 0f; foreach (var s in Game.Place.Spots) if (Game.Ground.Stand(s.At.x, s.At.y, s.At.z, out _)) for (var a = 0; a < 360 && best < 11f; a += 15) { var far = Clear(s.At, a); if (far > best) { best = far; way = a; from = s.At; } } Check(best > 7f, $"finds {best:0.0} m of floor");
            yield return Stride("walk", from, way, .5f, false, 2.4f, false); yield return Stride("jog", from, way, 1f, false, 2.2f, false); yield return Stride("run", from, way, 1f, true, 1.5f, false); yield return Stride("turn", from, way, 1f, true, 1.1f, true); yield return Stride("roll", from, way, 1f, true, 1.1f, false, true); yield return Stride("hand", from, way, 0f, false, 1.1f, false, true);
            foreach (var d in Game.Place.Decks) if (d.Slope > .3f && d.HalfZ > 2.5f && d.Shift == null) { yield return Stride("up", d.World(0f, .6f - d.HalfZ), d.Yaw, 1f, false, 1.8f, false); yield return Stride("down", d.World(0f, d.HalfZ - .6f), d.Yaw + 180f, 1f, true, 1.1f, false); break; }
        }

        private float Clear(P3 from, float yaw) { var r = yaw * Mathf.Deg2Rad; for (var d = .25f; d < 12f; d += .25f) if (!Game.Ground.Stand(from.x + Mathf.Sin(r) * d, from.y, from.z + Mathf.Cos(r) * d, out var y) || Mathf.Abs(y - from.y) > .5f) return d - .25f; return 12f; }

        private IEnumerator Stride(string name, P3 from, float yaw, float push, bool run, float seconds, bool back, bool falls = false)
        {
            Me.body.At = from; Me.body.yaw = yaw; Me.body.vx = Me.body.vz = 0f; _client.Yaw = yaw; yield return new WaitForSecondsRealtime(.6f);
            var eye = new GameObject("Side").AddComponent<Camera>(); eye.CopyFrom(_client.Look.View); eye.enabled = false; eye.fieldOfView = 30f; eye.aspect = StrideWide / (float)StrideTall; var shots = new List<RenderTexture>(); var actor = _client.Look.Actor(Me.key); var stride = actor.Stride; var first = new RenderTexture(StrideWide, StrideTall, 24); eye.targetTexture = first; eye.Render(); eye.targetTexture = null; first.Release(); Destroy(first); yield return new WaitForSecondsRealtime(.3f); // the first picture of a new camera takes half a second
            if (falls) { var b = Me.body; b.leap = from; b.y = from.y + 1.1f; b.top = from.y + GorgeAir.Hard + 1.2f; b.rise = -3f; b.vx = Mathf.Sin(yaw * Mathf.Deg2Rad) * GorgeWalk.Run * push; b.vz = Mathf.Cos(yaw * Mathf.Deg2Rad) * GorgeWalk.Run * push; b.breath = 100f; b.mode = Mode.Air; }
            var held = new Vector3[2]; var down = new bool[2]; var since = new float[2]; float slid = 0f, air = 0f, longest = 0f, top = 0f; int steps = 0, landed = actor.Steps; var began = Time.unscaledTime; var r = yaw * Mathf.Deg2Rad; var skids = 0; void Trod(GorgeFootEvent e, bool own) { if (own && e.Kind == GorgeFootKind.Skid) skids++; if (own && e.Kind == GorgeFootKind.Land) down[(int)e.Side] = false; } _client.Look.Trod += Trod;
            _client.Puppet = () => { var t = Time.unscaledTime - began; var k = t > seconds ? 0f : back && t > seconds * .6f ? -push : push; return new GorgeInput { mx = Mathf.Sin(r) * k, mz = Mathf.Cos(r) * k, run = run, yaw = yaw }; };
            while (Time.unscaledTime - began < seconds + .5f)
            {
                yield return new WaitForEndOfFrame(); var at = actor.At; top = Mathf.Max(top, new Vector2(Me.body.vx, Me.body.vz).magnitude);
                for (var i = 0; i < 2; i++) { if (stride.Down(i)) { since[i] = down[i] ? since[i] + Time.unscaledDeltaTime : 0f; if (since[i] < .06f) held[i] = stride.Foot(i); else slid = Mathf.Max(slid, Vector3.Distance(stride.Foot(i), held[i])); } down[i] = stride.Down(i); }
                if (stride.Flies) { air += Time.unscaledDeltaTime; longest = Mathf.Max(longest, air); } else air = 0f;
                if (shots.Count < 72 && Time.unscaledTime - began > shots.Count * .033f) { eye.transform.position = at + Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward * 3.4f + Vector3.up * .8f; eye.transform.LookAt(at + Vector3.up * .72f); var rt = new RenderTexture(StrideWide, StrideTall, 24); eye.targetTexture = rt; eye.Render(); eye.targetTexture = null; shots.Add(rt); }
            }
            _client.Puppet = null; _client.Look.Trod -= Trod; steps = actor.Steps - landed; Destroy(eye.gameObject); Check(slid < .012f, $"{name}: a planted foot moves {slid * 100f:0.0} cm"); Check(push == 0f || steps > 1, $"{name}: {steps} steps, fastest {top:0.00} m/s, longest flight {longest:0.00} s"); if (push < .6f) Check(longest < .02f, $"{name}: no flight in a slow walk"); if (run) Check(longest > (back ? .04f : .08f), $"{name}: a runner flies"); Check(skids == (run ? back ? 2 : 1 : 0), $"{name}: drags the feet {skids} times");
            const int across = 12; var rows = (shots.Count + across - 1) / across; var sheet = new Texture2D(StrideWide * across, StrideTall * rows, TextureFormat.RGB24, false); for (var i = 0; i < shots.Count; i++) { RenderTexture.active = shots[i]; sheet.ReadPixels(new Rect(0f, 0f, StrideWide, StrideTall), i % across * StrideWide, (rows - 1 - i / across) * StrideTall); RenderTexture.active = null; shots[i].Release(); Destroy(shots[i]); }
            sheet.Apply(); if (_folder != null) { File.WriteAllBytes(Path.Combine(_folder, "stride-" + name + ".png"), sheet.EncodeToPNG()); _shots++; } Destroy(sheet);
        }
    }
}
