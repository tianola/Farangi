using System;
using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>Where feet can go, read from the sculpted ground.</summary>
    [Serializable]
    public sealed class RimWalk
    {
        public float X0, Z0, Step = .1f; public int Nx, Nz; public float[] Height = new float[0]; public bool[] Open = new bool[0];

        public bool Free(float x, float z) { int i = Mathf.RoundToInt((x - X0) / Step), j = Mathf.RoundToInt((z - Z0) / Step); return i >= 0 && j >= 0 && i < Nx && j < Nz && Open[i * Nz + j]; }
        public float Ground(float x, float z)
        {
            float u = Mathf.Clamp((x - X0) / Step, 0f, Nx - 1.001f), v = Mathf.Clamp((z - Z0) / Step, 0f, Nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j;
            return Mathf.Lerp(Mathf.Lerp(Height[i * Nz + j], Height[i * Nz + j + 1], v), Mathf.Lerp(Height[(i + 1) * Nz + j], Height[(i + 1) * Nz + j + 1], v), u);
        }
        /// <summary>One step. It slides along an edge instead of stopping, and never leaves the ground.</summary>
        public Vector3 Go(Vector3 from, Vector3 by)
        {
            var parts = Mathf.Max(1, Mathf.CeilToInt(new Vector2(by.x, by.z).magnitude / (Step * .5f))); by /= parts;
            for (var k = 0; k < parts; k++)
            {
                if (Free(from.x + by.x, from.z + by.z)) { from.x += by.x; from.z += by.z; continue; }
                var moved = false; for (var a = 15; a <= 90 && !moved; a += 15) foreach (var s in new[] { 1f, -1f }) { var q = Quaternion.Euler(0f, a * s, 0f) * by * Mathf.Max(.45f, Mathf.Cos(a * Mathf.Deg2Rad)); if (!Free(from.x + q.x, from.z + q.z)) continue; from.x += q.x; from.z += q.z; moved = true; break; }
                if (!moved) break;
            }
            from.y = Ground(from.x, from.z); return from;
        }
    }

    /// <summary>How far it is to the nearest rock, on a coarse grid. The camera uses it to stay out of walls.</summary>
    [Serializable]
    public sealed class RimRock
    {
        public Vector3 Low; public int Nx, Ny, Nz; public float Step = .25f; public float[] Far = new float[0];
        public float At(Vector3 p)
        {
            var q = (p - Low) / Step; if (Far.Length == 0 || q.x < 0f || q.y < 0f || q.z < 0f || q.x > Nx - 1.001f || q.y > Ny - 1.001f || q.z > Nz - 1.001f) return 9f; int i = (int)q.x, j = (int)q.y, k = (int)q.z; q -= new Vector3(i, j, k);
            float V(int a, int b, int c) => Far[((i + a) * Ny + j + b) * Nz + k + c]; float L(int a, int b) => Mathf.Lerp(V(a, b, 0), V(a, b, 1), q.z); return Mathf.Lerp(Mathf.Lerp(L(0, 0), L(0, 1), q.y), Mathf.Lerp(L(1, 0), L(1, 1), q.y), q.x);
        }
        /// <summary>How far a camera can back away from a point before it comes too near to rock.</summary>
        public float Back(Vector3 from, Vector3 way, float wish, float room)
        {
            var d = .3f; while (d < wish) { var near = At(from + way * d); if (near < room) return Mathf.Max(.45f, d - .05f); d += Mathf.Clamp(near - room, .04f, .3f); } return wish;
        }
    }

    /// <summary>The creature does not like to be stared at. It goes still and its eyes grow; look away and it calms down.</summary>
    public struct RimStare
    {
        public const float Notices = 1.6f, Full = 3.4f; public float Time;
        public void Tick(bool stared, float step) => Time = Mathf.Clamp(Time + (stared ? step : -step * 1.6f), 0f, Full);
        public float Wide => Mathf.InverseLerp(Notices, Full, Time); public bool Frozen => Time > Notices;
    }

    /// <summary>Paper people move only while nobody looks. They come one place closer, and they stop at the last one.</summary>
    [Serializable]
    public sealed class RimPaper
    {
        public const float Wait = 5f, TooNear = 1.5f; public int Place, Places = 1; private float _unseen;
        /// <summary>True when it has just moved.</summary>
        public bool Tick(bool seen, float distanceToNext, float step)
        {
            if (seen) { _unseen = 0f; return false; } _unseen += step; if (_unseen < Wait || Place >= Places - 1 || distanceToNext < TooNear) return false; _unseen = 0f; Place++; return true;
        }
    }

    /// <summary>What share of the screen's size is really drawn before it is sharpened up to fill it.</summary>
    public static class RimSharp
    {
        public const float Most = .8f, Least = .4f, Points = 1.6e6f;
        public static float Share(int width, int height) => Mathf.Clamp(Mathf.Sqrt(Points / Mathf.Max(1f, (float)width * height)), Least, Most);
    }
}
