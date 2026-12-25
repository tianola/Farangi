using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEditor;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Decides where every plant, stone, crag and tree stands. The shapes come from Art/Gorge/kit.py; the places go to one file
    /// that GorgeGreen draws from. Nothing here stands in a way that people use.
    /// </summary>
    internal sealed class GorgeField
    {
        private readonly GorgeRock _rock; private readonly GorgeTimber _timber; private readonly GorgePlace _place; private readonly List<(int kind, Vector3 at, Quaternion turn, float size)> _spots = new List<(int, Vector3, Quaternion, float)>(); private readonly List<GreenKind> _kinds = new List<GreenKind>(); private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
        private System.Random _dice; private float R(float a, float b) => a + (b - a) * (float)_dice.NextDouble(); private bool Chance(float p) => _dice.NextDouble() < p; private static float N(float x, float y) => GorgeRock.Noise(x, y);
        /// <summary>Where the trees of the farm stand. The first three are solid in the map too.</summary>
        private static readonly (float x, float z, int kind, float size, float yaw)[] Yard = { (-7.6f, -6.2f, 0, .82f, 25f), (19.2f, -11f, 2, 1f, 0f), (-19.2f, -21f, 1, .95f, 70f), (6f, -24.6f, 3, 1.1f, 0f), (-13f, -26f, 2, 1.15f, 200f), (22.6f, -25f, 1, 1.15f, 160f), (-24f, -9.5f, 4, 1.2f, 40f), (25.5f, -5f, 1, 1f, 300f), (-1f, -28f, 0, 1.05f, 110f), (13f, -28f, 1, 1.05f, 20f) };

        public GorgeField(GorgePlace place, GorgeRock rock, GorgeTimber timber) { _place = place; _rock = rock; _timber = timber; }

        private void Put(string kind, Vector3 at, Quaternion turn, float size) => _spots.Add((_index[kind], at, turn, size));
        private void Stand(string kind, float x, float z, float size, float sink = .015f) => Put(kind, new Vector3(x, GorgeRock.Hill(x, Mathf.Min(0f, z)) - sink * size, z), Quaternion.Euler(R(-5f, 5f), R(0f, 360f), R(-5f, 5f)), size);
        private bool Clear(Vector3 at, float wide, float down, float up, float deep) { if (!_rock.Free(at.x - wide, at.x + wide, at.y - down, at.y + up, at.z - deep, at.z + deep)) return false; var b = new Bounds(); b.SetMinMax(at - new Vector3(wide, down, deep), at + new Vector3(wide, up, deep)); foreach (var h in _timber.Homes) if (h.Intersects(b)) return false; return true; }

        public void Fill(GorgeGreen green, UnityEngine.Object store, string made)
        {
            var source = RimBuild.Arg("-gorgeKit"); if (source == null) throw new Exception("-gorgeKit <folder with the meshes of kit.py>");
            void Kinds(string id, int many, float near, float middle, float far, float cell, float keep = 1f, bool shadow = false, bool shrinks = true)
            {
                for (var k = 0; k < many; k++) { var g = new GreenKind { Id = id + k, Near = near, Middle = middle, Far = far, Cell = cell, Keep = keep, Shadow = shadow, Shrinks = shrinks, Levels = new GreenLevel[3] }; for (var l = 0; l < 3; l++) { var (mesh, mats) = RimBuild.Load($"{id}_{k}_{l}", source); foreach (var m in mats) { m.enableInstancing = true; EditorUtility.SetDirty(m); } g.Levels[l] = new GreenLevel { Mesh = mesh, Mats = mats }; } _index[id + k] = _kinds.Count; _kinds.Add(g); }
            }
            Kinds("grass", 4, 6f, 20f, 46f, 4f, .7f); Kinds("clover", 2, 4f, 11f, 24f, 4f, .6f); Kinds("fern", 4, 5f, 16f, 58f, 5f); Kinds("broad", 3, 5f, 18f, 46f, 5f); Kinds("flower", 3, 3.5f, 10f, 34f, 4f); Kinds("mushroom", 2, 4f, 12f, 22f, 4f); Kinds("lantern", 1, 7f, 20f, 60f, 6f); Kinds("bush", 2, 9f, 26f, 95f, 8f);
            Kinds("stone", 4, 6f, 18f, 70f, 6f, shadow: true); Kinds("crag", 6, 9f, 26f, 190f, 7f, shadow: true, shrinks: false); Kinds("vine", 4, 6f, 20f, 85f, 6f); Kinds("root", 3, 8f, 24f, 80f, 7f); Kinds("tree", 5, 9f, 30f, 200f, 6f, shadow: true, shrinks: false); Kinds("ledgetree", 3, 8f, 26f, 170f, 6f, shadow: true, shrinks: false);
            Farm(); for (var side = 0; side < 2; side++) Wall(side == 1); Decks(); Below();
            // Mixed once, so that a cell that is thinned afar loses copies evenly.
            _dice = new System.Random(1); var order = _spots.OrderBy(_ => _dice.Next()).ToArray(); var path = made + "Field.bytes"; using (var w = new BinaryWriter(File.Create(path))) { w.Write(order.Length); foreach (var s in order) { w.Write((ushort)s.kind); w.Write(s.at.x); w.Write(s.at.y); w.Write(s.at.z); w.Write(s.turn.x); w.Write(s.turn.y); w.Write(s.turn.z); w.Write(s.turn.w); w.Write(s.size); } }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); green.Field = AssetDatabase.LoadAssetAtPath<TextAsset>(path); green.Kinds = _kinds.ToArray(); Debug.Log("[Gorge] field: " + string.Join(", ", _spots.GroupBy(s => _kinds[s.kind].Id.TrimEnd("0123456789".ToCharArray())).Select(g => g.Key + " " + g.Count())));
        }

        private void Farm()
        {
            _dice = new System.Random(5); var trees = new List<Vector2>(); foreach (var t in Yard) { trees.Add(new Vector2(t.x, t.z)); Put("tree" + t.kind, new Vector3(t.x, GorgeRock.Hill(t.x, t.z) - .06f, t.z), Quaternion.Euler(0f, t.yaw, 0f), t.size); }
            for (var k = 0; k < 900; k++) { float x = R(-92f, 88f), z = R(-74f, -3f); if (Mathf.Abs(x) < 24f && z > -29f) continue; if (z > _rock.Front(x, 0f, false) - 1.6f) continue; var near = 4.4f + 2.5f * (N(x * .06f, z * .06f) + 1f); var at = new Vector2(x, z); if (trees.Any(t => (t - at).sqrMagnitude < near * near)) continue; trees.Add(at); var kind = N(x * .03f + 9f, z * .03f) > .1f ? Chance(.7f) ? 1 : 3 : _dice.Next(5); Put("tree" + kind, new Vector3(x, GorgeRock.Hill(x, z) - .15f, z), Quaternion.Euler(R(-3f, 3f), R(0f, 360f), R(-3f, 3f)), R(.8f, 1.35f)); }
            var before = _spots.Count; foreach (var t in trees) for (var k = 0; k < 7; k++) { var a = R(0f, 6.28f); var d = R(.55f, 2.4f); float x = t.x + Mathf.Cos(a) * d, z = t.y + Mathf.Sin(a) * d; if (Open(x, z) < .5f) continue; Stand(k < 3 ? "fern" + _dice.Next(4) : k == 3 ? "mushroom" + _dice.Next(2) : k == 4 ? "broad" + _dice.Next(3) : k == 5 ? "clover" + _dice.Next(2) : "stone" + _dice.Next(4), x, z, k == 6 ? R(.12f, .4f) : k == 3 ? R(.7f, 1.3f) : R(.7f, 1.3f)); }
            // the open ground: what grows depends on how worn it is, and on slow patches
            for (var gx = -70; gx < 66; gx++) for (var gz = -60; gz < 4; gz++)
            {
                var edge = Mathf.Max(Mathf.Abs(gx + .5f) - 20f, -24f - gz - .5f); var out_ = edge > 0f; var far = edge > 14f; var many = far ? 6 : out_ ? 11 : 20; for (var k = 0; k < many; k++)
                {
                    float x = gx + R(0f, 1f), z = gz + R(0f, 1f), open = Open(x, z); if (open <= 0f) continue; var wild = Mathf.Clamp01(N(x * .16f, z * .16f) * .8f + .45f); if (!Chance(open * (.55f + .45f * wild))) continue;
                    var rim = GorgeRock.Worn(x, z) > .05f; var kind = rim || !out_ && wild < .35f ? Chance(.6f) ? 0 : 3 : wild > .72f ? Chance(.6f) ? 2 : 1 : Chance(.6f) ? 1 : Chance(.5f) ? 3 : 0; Stand("grass" + kind, x, z, R(.75f, 1.25f) * (far ? 1.9f : out_ ? 1.35f : 1f));
                }
                float cx = gx + R(0f, 1f), cz = gz + R(0f, 1f), o = Open(cx, cz); if (o < .4f) continue; var patch = N(cx * .22f + 40f, cz * .22f);
                if (!far && patch > .05f) for (var k = 0; k < 2; k++) { float x = cx + R(-.4f, .4f), z = cz + R(-.4f, .4f); if (Open(x, z) > .4f) Stand("clover" + _dice.Next(2), x, z, R(.8f, 1.5f)); }
                var colour = N(cx * .13f - 30f, cz * .13f); if (!far && Mathf.Abs(colour) > .28f && Chance(.75f)) for (var k = 0; k < 3; k++) { float x = cx + R(-.6f, .6f), z = cz + R(-.6f, .6f); if (Open(x, z) > .5f) Stand("flower" + (colour > 0f ? Chance(.75f) ? 0 : 2 : Chance(.7f) ? 1 : 2), x, z, R(.8f, 1.3f)); }
                if (Chance(out_ ? .38f : .10f)) Stand("fern" + _dice.Next(4), cx, cz, R(.7f, 1.4f)); if (Chance(out_ ? .14f : .06f)) Stand("broad" + _dice.Next(3), cx, cz, R(.7f, 1.4f)); if (Chance(out_ ? .05f : 0f)) Stand("bush" + _dice.Next(2), cx, cz, R(.7f, 1.6f)); if (Chance(out_ ? .05f : .03f)) Stand("stone" + _dice.Next(4), cx, cz, out_ ? R(.2f, 1.1f) : R(.06f, .20f)); if (Chance(out_ ? .012f : .003f)) Stand("lantern0", cx, cz, R(.8f, 1.5f));
            }
            // round the house, the well and the edge of the yard, where nobody walks
            for (var k = 0; k < 150; k++) { var side = k % 3; float off = k % 4 < 2 ? .95f : .25f, x = side == 0 ? R(7.9f, 18.1f) : side == 1 ? 7.7f - off - R(0f, .3f) : 18.3f + off + R(0f, .3f), z = side == 0 ? -22.3f - off - R(0f, .4f) : R(-22f, -14.2f); Stand(k % 4 == 0 ? "broad" + _dice.Next(3) : k % 4 == 1 ? "fern" + _dice.Next(4) : "flower" + _dice.Next(3), x, z, R(.6f, 1.05f)); }
            for (var x = -20f; x < 20f; x += .55f) for (var s = 0; s < 3; s++) { float a = s == 0 ? x : s == 1 ? -20.4f - R(0f, .9f) : 20.4f + R(0f, .9f), b = s == 0 ? -24.4f - R(0f, .9f) : -12f + x * .58f; Stand(Chance(.22f) ? "bush" + _dice.Next(2) : Chance(.55f) ? "fern" + _dice.Next(4) : Chance(.5f) ? "grass2" : "broad" + _dice.Next(3), a, b, R(.7f, 1.35f)); }
        }

        /// <summary>How much may grow at a place on the farm: nothing on beds, floors, paths and past the edge.</summary>
        private float Open(float x, float z)
        {
            if (z > _rock.Front(x, 0f, false) - .12f) return 0f; if (x > 7.2f && x < 18.8f && z > -22.8f && z < -13.4f) return 0f; if (z > -.35f && (Mathf.Abs(x) > 5f && !(x < -19f || x > 6.5f) || x > 3.8f && x < 5.6f)) return 0f; if (new Vector2(x + 4.5f, z + 16.9f).sqrMagnitude < 1.2f) return 0f;
            var worn = GorgeRock.Worn(x, z); return Mathf.Clamp01(1f - worn * 1.5f);
        }

        private void Wall(bool far)
        {
            _dice = new System.Random(far ? 31 : 17); var out_ = far ? Vector3.back : Vector3.forward; var look = Quaternion.LookRotation(out_); var crags = 0;
            for (var gx = -94f; gx < 84f; gx += 3.1f) for (var gy = far ? 27f : 1.5f; gy > -204f; gy -= gy > -122f ? 2.9f : 3.8f)
            {
                float x = gx + R(-1.4f, 1.4f), y = gy + R(-1.3f, 1.3f); if (!far && y > -1.6f && Mathf.Abs(x) < 22f) continue; if (Mathf.Abs(x) > 52f && Chance(.35f)) continue; var z = _rock.Front(x, y, far); var damp = GorgeRock.Damp(y);
                for (var tries = 0; tries < 3; tries++)
                {
                    var size = R(.65f, 1.7f) * (Mathf.Abs(x) > 50f ? 1.6f : 1f) * (1f - .28f * tries); var at = new Vector3(x, y, z) - out_ * (size * R(.25f, .6f)); if (!Clear(at + out_ * size * .6f, 2.1f * size, 1.9f * size, 1.7f * size, 1.0f * size)) continue;
                    Put("crag" + _dice.Next(6), at, look * Quaternion.Euler(R(-9f, 9f), R(-22f, 22f), R(-12f, 12f)), size); crags++;
                    // what lives on its top, and what hangs over its lip
                    for (var k = 0; k < 4; k++) if (Chance(.75f * damp + .08f)) { var q = at + Vector3.up * (size * R(1.0f, 1.35f)) + out_ * (size * R(.1f, .8f)) + Vector3.right * (size * R(-1.1f, 1.1f)); var g = _dice.Next(7); Put(g < 3 ? "fern" + _dice.Next(4) : g == 3 ? "bush" + _dice.Next(2) : g == 4 ? "broad" + _dice.Next(3) : g == 5 ? "grass2" : "fern2", q, Quaternion.Euler(far ? -14f : 14f, R(0f, 360f), 0f), R(.8f, 1.6f)); }
                    for (var k = 0; k < 2; k++) if (Chance(.8f * damp)) { var l = _dice.Next(4); var q = at + Vector3.up * (size * R(.5f, 1.1f)) + out_ * (size * R(.85f, 1.15f)) + Vector3.right * (size * R(-1.2f, 1.2f)); if (Clear(q + Vector3.down * 2f, .3f, 1.5f + l, 2f, .3f)) Put("vine" + l, q, look * Quaternion.Euler(0f, R(-25f, 25f), 0f), R(.8f, 1.3f)); } break;
                }
            }
            for (var k = 0; k < 8600; k++)
            {
                float x = R(-70f, 66f), y = k < 5200 ? far ? R(-96f, 26f) : R(-96f, -.6f) : k < 8000 ? R(-122f, -80f) : R(-206f, -196f); var damp = GorgeRock.Damp(y); if (!Chance(.12f + .88f * damp)) continue; var z = _rock.Front(x, y, far); var at = new Vector3(x, y, z); var g = _dice.Next(20);
                if (g < 9) { if (Clear(at, .35f, .3f, .5f, .4f)) Put((g < 6 ? "fern" + _dice.Next(4) : "broad" + _dice.Next(3)), at - out_ * .05f, Quaternion.FromToRotation(Vector3.up, (Vector3.up + out_ * .9f).normalized) * Quaternion.Euler(0f, R(0f, 360f), 0f), R(.8f, 1.7f)); }
                else if (g < 17) { var l = _dice.Next(4); var long_ = new[] { 1f, 2f, 3.7f, 5.5f }[l]; if (Clear(at + out_ * .15f, .3f, long_, .1f, .3f)) Put("vine" + l, at + out_ * .10f, look * Quaternion.Euler(0f, R(-25f, 25f), 0f), R(.85f, 1.25f)); }
                else if (g < 19) { if (Clear(at, .8f, 2.6f, .3f, .4f)) Put("root" + _dice.Next(3), at, look, R(.8f, 1.5f)); } else if (Clear(at, .7f, .4f, .8f, .8f)) Put("bush" + _dice.Next(2), at, look * Quaternion.Euler(40f, R(0f, 360f), 0f), R(.7f, 1.5f));
            }
            for (int k = 0, done = 0; k < 600 && done < (far ? 46 : 38); k++) { float x = R(-66f, 62f), y = far ? R(-62f, 18f) : R(-62f, -5f), size = R(.75f, 1.35f); var at = new Vector3(x, y, _rock.Front(x, y, far)); if (!Clear(at + out_ * 1.8f * size + Vector3.up * 2.2f * size, 2f * size, 2.6f * size, 2.8f * size, 2.2f * size)) continue; Put("ledgetree" + _dice.Next(3), at, look * Quaternion.Euler(0f, R(-20f, 20f), 0f), size); done++; }
            // over the edge at the top, and the wood that crowns the other side
            for (var x = -80f; x < 76f; x += .42f) { if (!far && (Mathf.Abs(x - 9.5f) < 5.4f || Mathf.Abs(x + 16.5f) < 2.7f || Mathf.Abs(x + 8f) < 1.7f)) continue; var top = far ? _rock.Top(x) : GorgeRock.Hill(x, 0f); var z = _rock.Front(x, top - .4f, far); var l = _dice.Next(far ? 4 : 3); Put("vine" + l, new Vector3(x, top - .06f, z + out_.z * .06f), look * Quaternion.Euler(0f, R(-25f, 25f), 0f), R(.7f, 1.2f)); if (Chance(.45f)) Put(Chance(.7f) ? "fern" + _dice.Next(4) : "bush" + _dice.Next(2), new Vector3(x, top - .04f, z - out_.z * R(.15f, .5f)), Quaternion.Euler(0f, R(0f, 360f), 0f), R(.6f, far ? 1.7f : 1f)); }
            if (!far) return; for (var k = 0; k < 90; k++) { var x = R(-84f, 78f); var d = R(1f, 22f); Put("tree" + (Chance(.5f) ? 1 : _dice.Next(5)), new Vector3(x, _rock.Top(x) + d * .1f - .3f, _rock.Front(x, _rock.Top(x) - .4f, true) + d), Quaternion.Euler(R(-4f, 4f), R(0f, 360f), R(-4f, 4f)), R(.8f, 1.5f)); }
        }

        // The forest hangs: the same trees as above, turned over. At the bottom the farm's own field grows once more, thinner.
        private void Below()
        {
            _dice = new System.Random(91); var hung = 0; foreach (var limb in _timber.Limbs.OrderBy(_ => _dice.Next()).ToArray()) { if (hung > 95) break; var k = _dice.Next(5); var size = R(.85f, 1.7f); for (var tries = 0; tries < 3; tries++, size *= .72f) { var tall = _kinds[_index["tree" + k]].Levels[0].Mesh.bounds.max.y * size; if (!Clear(limb + Vector3.down * (tall * .5f + .8f), 1.5f * size, tall * .5f - .4f, tall * .5f - .6f, 1.5f * size)) continue; Put("tree" + k, limb + Vector3.up * .3f, Quaternion.Euler(180f + R(-6f, 6f), R(0f, 360f), 0f), size); hung++; break; } }
            foreach (var limb in _timber.Limbs) for (var k = 0; k < 3; k++) { var at = limb + new Vector3(R(-1.2f, 1.2f), R(-.1f, .3f), R(-1.4f, 1.4f)); if (Clear(at + Vector3.down * 2f, .3f, 2f, 1.6f, .3f)) Put(k == 0 ? "root" + _dice.Next(3) : "vine" + (1 + _dice.Next(3)), at, Quaternion.Euler(0f, R(0f, 360f), 0f), R(.9f, 1.8f)); }
            foreach (var d in _place.Decks.Where(d => d.Look == "rock")) for (var k = 0; k < d.HalfX * d.HalfZ * .7f; k++) { var w = d.World(R(-1f, 1f) * d.HalfX, R(-1f, 1f) * d.HalfZ); if (_place.Spots.Any(s => Mathf.Abs(s.At.y - w.y) < 1f && P3.Flat(s.At, w) < .8f)) continue; Put(Chance(.4f) ? "stone" + _dice.Next(4) : Chance(.45f) ? "mushroom" + _dice.Next(2) : Chance(.4f) ? "lantern0" : "grass" + _dice.Next(4), GorgeRock.V(w) + Vector3.down * .03f, Quaternion.Euler(0f, R(0f, 360f), 0f), R(.4f, .85f)); }
            foreach (var d in _place.Decks.Where(d => d.Look == "nest")) for (var k = 0; k < d.HalfX * d.HalfZ * 3.4f; k++) { var w = d.World(R(-1f, 1f) * d.HalfX, R(-1f, 1f) * d.HalfZ); if (_place.Spots.Any(s => Mathf.Abs(s.At.y - w.y) < 1f && P3.Flat(s.At, w) < .8f)) continue; Put(Chance(.45f) ? "clover" + _dice.Next(2) : Chance(.4f) ? "mushroom" + _dice.Next(2) : Chance(.3f) ? "lantern0" : "fern" + _dice.Next(4), GorgeRock.V(w), Quaternion.Euler(0f, R(0f, 360f), 0f), R(.5f, .95f)); }
            var low = GorgeTimber.Down; foreach (var s in _spots.Where(s => s.at.y > -1.2f && s.at.y < 9f && s.at.z > -30f && s.at.z < 3f && Mathf.Abs(s.at.x) < 46f).ToArray()) { var at = s.at + low; if (at.z < _rock.Front(at.x, at.y, false) - .2f || at.z > GorgeTimber.Edge(at.x) - .15f || _kinds[s.kind].Id.StartsWith("vine")) continue; if (_kinds[s.kind].Id.StartsWith("tree") ? at.z > 12f : Chance(.5f)) _spots.Add((s.kind, at, s.turn, s.size)); }
            Debug.Log($"[Gorge] {hung} trees hang in the forest");
        }

        // Threads of green under the edges of the town's floors: people have lived there long enough for it to grow.
        private void Decks()
        {
            _dice = new System.Random(77); foreach (var d in _place.Decks)
            {
                if (d.Y > -5f || d.Y < -120f || d.Shift != null || d.Look == "nest" || d.Look == "bough" || d.Look == "earth" || d.Look == "moss" || d.Look == "stairs") continue; var share = d.Y < -40f ? .12f : .55f;
                foreach (var s in new[] { -1f, 1f }) for (var t = -d.HalfZ + .3f; t < d.HalfZ; t += .8f) if (Chance(share)) Hang(d, s * (d.HalfX + .02f), t); foreach (var s in new[] { -1f, 1f }) for (var t = -d.HalfX + .3f; t < d.HalfX; t += .8f) if (Chance(share)) Hang(d, t, s * (d.HalfZ + .02f));
            }
            void Hang(Deck d, float x, float z) { var w = d.World(x, z); var l = _dice.Next(3); var at = new Vector3(w.x, w.y - .10f, w.z); if (!_rock.Free(at.x - .12f, at.x + .12f, at.y - new[] { .9f, 1.8f, 3.2f }[l] - .8f, at.y - .75f, at.z - .12f, at.z + .12f)) return; Put("vine" + l, at, Quaternion.Euler(0f, R(0f, 360f), 0f), R(.6f, 1f)); }
        }
    }
}
