using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace StorybookFarm.Gorge
{
    [Serializable] public struct GreenLevel { public Mesh Mesh; public Material[] Mats; }

    /// <summary>One shape that stands in many places: how far each of its three meshes reaches, in metres.</summary>
    [Serializable]
    public sealed class GreenKind { public string Id; public GreenLevel[] Levels; public float Near, Middle, Far, Cell, Keep = 1f; public bool Shadow, Shrinks; }

    /// <summary>
    /// Draws everything that is repeated: grass, plants, rocks, trees. Places come from a baked file and stand in small cells;
    /// each frame the cells in view are drawn full, light or far, all copies of a shape together.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class GorgeGreen : MonoBehaviour
    {
        public TextAsset Field; public GreenKind[] Kinds = new GreenKind[0]; public Camera Eye;
        /// <summary>How far the detail reaches: 1 on a computer, less on a phone.</summary>
        public static float Rich = 1f; private const float Tall = 90f; // the air hides everything higher or lower than this
        public int Copies { get; private set; } public int Drawn { get; private set; } public long Triangles { get; private set; }

        private struct Patch { public int Kind, Start, Count; }
        private sealed class Cell { public Bounds Box; public float Far; public bool Shadow; public readonly List<Patch> Patches = new List<Patch>(); }
        private sealed class Heap { public Matrix4x4[] At = new Matrix4x4[256]; public int Count; public Bounds Box; }
        private Matrix4x4[] _all; private Cell[] _cells; private Heap[] _heaps; private MaterialPropertyBlock[] _blocks; private readonly Plane[] _planes = new Plane[6]; private const int Most = 1023; private static readonly int Grow = Shader.PropertyToID("_RimGrow");

        private void OnEnable() => _cells = null;

        /// <summary>Reads the baked places and sorts them into cells.</summary>
        public void Read()
        {
            using var f = new BinaryReader(new MemoryStream(Field.bytes)); var n = f.ReadInt32(); var kind = new int[n]; var at = new Vector3[n]; var turn = new Quaternion[n]; var size = new float[n]; var order = new int[n]; var key = new (int, int, int, int, int)[n];
            for (var i = 0; i < n; i++) { kind[i] = f.ReadUInt16(); at[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); turn[i] = new Quaternion(f.ReadSingle(), f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); size[i] = f.ReadSingle(); order[i] = i; var c = Kinds[kind[i]].Cell; key[i] = (Mathf.RoundToInt(c * 10f), Mathf.FloorToInt(at[i].x / c), Mathf.FloorToInt(at[i].y / c), Mathf.FloorToInt(at[i].z / c), kind[i]); }
            Array.Sort(key, order); _all = new Matrix4x4[n]; var cells = new List<Cell>(); Cell cell = null; for (var i = 0; i < n; i++)
            {
                var k = key[i]; var o = order[i]; _all[i] = Matrix4x4.TRS(at[o], turn[o], Vector3.one * size[o]); var g = Kinds[k.Item5]; var last = i > 0 ? key[i - 1] : default; var fresh = i == 0 || (k.Item1, k.Item2, k.Item3, k.Item4) != (last.Item1, last.Item2, last.Item3, last.Item4);
                if (fresh) cells.Add(cell = new Cell { Box = new Bounds(at[o], Vector3.zero) }); if (fresh || last.Item5 != k.Item5) cell.Patches.Add(new Patch { Kind = k.Item5, Start = i }); var p = cell.Patches[^1]; p.Count++; cell.Patches[^1] = p;
                var b = g.Levels[0].Mesh.bounds; var r = Mathf.Max(b.min.magnitude, b.max.magnitude) * size[o]; cell.Box.Encapsulate(new Bounds(at[o], Vector3.one * (r * 2f))); cell.Far = Mathf.Max(cell.Far, g.Far); cell.Shadow |= g.Shadow;
            }
            _cells = cells.ToArray(); Copies = n; _heaps = new Heap[Kinds.Length * 3]; for (var i = 0; i < _heaps.Length; i++) _heaps[i] = new Heap(); _blocks = new MaterialPropertyBlock[Kinds.Length];
            for (var i = 0; i < Kinds.Length; i++) _blocks[i] = new MaterialPropertyBlock();
        }

        private void LateUpdate() { if (Eye == null) return; var began = GorgeCost.Begin(); Draw(Eye); GorgeCost.End("green", began); }

        /// <summary>Draws what one camera sees, in the frame that is about to be rendered.</summary>
        public void Draw(Camera eye)
        {
            if (Field == null) return; if (_cells == null) Read(); var from = eye.transform.position; GeometryUtility.CalculateFrustumPlanes(eye, _planes); foreach (var h in _heaps) h.Count = 0; Drawn = 0; Triangles = 0;
            foreach (var c in _cells)
            {
                if (Mathf.Abs(c.Box.center.y - from.y) > Tall) continue; var far = c.Box.SqrDistance(from); var most = c.Far * Rich; if (far > most * most || !Seen(c)) continue; far = Mathf.Sqrt(far);
                foreach (var p in c.Patches)
                {
                    var k = Kinds[p.Kind]; if (far > k.Far * Rich) continue; var level = far < k.Near * Rich ? 0 : far < k.Middle * Rich ? 1 : 2; var count = level == 2 ? Mathf.CeilToInt(p.Count * k.Keep) : p.Count; if (count == 0) continue;
                    var h = _heaps[p.Kind * 3 + level]; if (h.Count + count > h.At.Length) Array.Resize(ref h.At, Mathf.Max(h.At.Length * 2, h.Count + count)); Array.Copy(_all, p.Start, h.At, h.Count, count); if (h.Count == 0) h.Box = c.Box; else h.Box.Encapsulate(c.Box); h.Count += count;
                }
            }
            for (var i = 0; i < _heaps.Length; i++)
            {
                var h = _heaps[i]; if (h.Count == 0) continue; var k = Kinds[i / 3]; var level = k.Levels[i % 3]; var block = _blocks[i / 3]; var end = k.Far * Rich; block.SetVector(Grow, k.Shrinks ? new Vector4(end, 1f / (end * .3f)) : Vector4.zero); Drawn += h.Count;
                for (var s = 0; s < level.Mats.Length; s++)
                {
                    Triangles += (long)h.Count * level.Mesh.GetIndexCount(s) / 3; var how = new RenderParams(level.Mats[s]) { camera = eye, matProps = block, receiveShadows = true, worldBounds = h.Box, shadowCastingMode = k.Shadow && i % 3 < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off };
                    for (var a = 0; a < h.Count; a += Most) Graphics.RenderMeshInstanced(how, level.Mesh, s, h.At, Mathf.Min(Most, h.Count - a), a);
                }
            }
        }

        // What casts a shadow is drawn a little outside the view too, or its shadow would jump in.
        private bool Seen(Cell c)
        {
            Vector3 m = c.Box.center, e = c.Box.extents; if (c.Shadow) e += Vector3.one * 5f;
            for (var i = 0; i < 6; i++) { var n = _planes[i].normal; if (n.x * m.x + n.y * m.y + n.z * m.z + _planes[i].distance + Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z < 0f) return false; } return true;
        }
    }
}
