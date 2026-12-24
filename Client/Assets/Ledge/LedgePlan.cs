using UnityEngine;

namespace StorybookFarm.Ledge
{
    // Where you can walk. Plain rectangles in the metres of the models: x along the gorge, y away from it.
    public static class LedgePlan
    {
        public const float Body = .20f, Gorge = 34f;
        private static readonly Rect[] open = { Box(-2.38f, 2.38f, .36f, 2.86f), Box(1.32f, 2.10f, -.3f, .7f), Box(-4.62f, 4.42f, -2.66f, -.02f) };
        private static readonly Rect[] full =
        {
            Box(-2.4f, .99f, .3f, .96f), Box(-2.4f, -1.52f, 1.82f, 2.6f), Box(-2.4f, -1.12f, 2.34f, 3f), Box(-.86f, .16f, 2.28f, 3f), Box(1.80f, 2.4f, 1.38f, 2.66f), Box(.98f, 1.62f, 1.95f, 2.72f), Box(.44f, .80f, 1.54f, 1.90f), Box(1.5f, 2.4f, 2.55f, 3f),
            Box(2.78f, 3.98f, -.62f, 0f), Box(2.40f, 3.06f, -1.38f, -.72f), Box(1.34f, 2.2f, -2.42f, -1.72f), Box(.84f, 1.27f, -2.17f, -1.74f), Box(2.38f, 2.9f, -2.33f, -1.78f), Box(-.02f, .78f, -.5f, 0f), Box(-3.12f, -2.36f, -.86f, 0f), Box(-4.16f, -3.2f, -.72f, 0f),
            Box(-4.42f, -3.18f, -2.9f, -2.06f), Box(-3.05f, -2.85f, -2.9f, -2.5f), Box(-1.05f, -.85f, -2.9f, -2.5f), Box(3.95f, 4.5f, -2.9f, -2.2f), Box(3.9f, 4.4f, -1.2f, -.7f)
        };

        private static Rect Box(float x0, float x1, float y0, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);
        public static Vector3 At(float x, float y, float z) => new Vector3(-x, z, -y);
        public static Vector2 Flat(Vector3 p) => new Vector2(-p.x, -p.z);

        public static bool Free(Vector2 p)
        {
            var inside = false; foreach (var r in open) inside |= p.x > r.xMin + Body && p.x < r.xMax - Body && p.y > r.yMin + (r.yMin < -1f ? Body : 0f) && p.y < r.yMax - (r.yMax > 2f || r.yMax < 0f ? Body : 0f);
            if (!inside) return false;
            foreach (var r in full) if (p.x > r.xMin - Body && p.x < r.xMax + Body && p.y > r.yMin - Body && p.y < r.yMax + Body) return false;
            return true;
        }

        public static Vector2 Move(Vector2 from, Vector2 by)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(by.magnitude / .05f)); by /= steps;
            for (var i = 0; i < steps; i++) { if (Free(from + by)) from += by; else if (Free(from + new Vector2(by.x, 0f))) from.x += by.x; else if (Free(from + new Vector2(0f, by.y))) from.y += by.y; }
            return from;
        }
    }
}
