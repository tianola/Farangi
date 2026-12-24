using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // Collects flat-shaded solids into one mesh.
    public sealed class CliffShape
    {
        private readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<int> corners = new List<int>();
        public bool Empty => points.Count == 0;

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a).normalized; var i = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            corners.Add(i); corners.Add(i + 1); corners.Add(i + 2);
        }

        // Turns the face away from a point inside the solid.
        public void Out(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a - inside) >= 0f) Tri(a, b, c); else Tri(a, c, b);
        }

        public void Box(Vector3 centre, Vector3 size, float yaw = 0f) => Box(centre, size, Quaternion.Euler(0f, yaw, 0f));

        public void Box(Vector3 centre, Vector3 size, Quaternion turn)
        {
            Vector3 x = turn * Vector3.right * size.x * .5f, y = turn * Vector3.up * size.y * .5f, z = turn * Vector3.forward * size.z * .5f;
            Face(centre + x, y, z); Face(centre - x, z, y); Face(centre + y, z, x); Face(centre - y, x, z); Face(centre + z, x, y); Face(centre - z, y, x);
        }

        private void Face(Vector3 c, Vector3 u, Vector3 v) => Quad(c - u - v, c + u - v, c + u + v, c - u + v);

        // A round solid from one ring to another; a radius of zero gives a cone.
        public void Round(Vector3 from, Vector3 to, float r0, float r1, int sides = 10, bool caps = true)
        {
            var axis = (to - from).normalized; var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(axis, u);
            var middle = (from + to) * .5f;
            for (var i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 da = u * Mathf.Cos(a) + v * Mathf.Sin(a), db = u * Mathf.Cos(b) + v * Mathf.Sin(b);
                if (r0 > 0f) Out(from + da * r0, from + db * r0, to + db * r1, middle);
                if (r1 > 0f) Out(from + da * r0, to + db * r1, to + da * r1, middle);
                if (!caps) continue;
                if (r0 > 0f) Out(from, from + db * r0, from + da * r0, middle);
                if (r1 > 0f) Out(to, to + da * r1, to + db * r1, middle);
            }
        }

        public void Disc(Vector3 centre, Vector3 facing, float radius, int sides = 14)
        {
            facing.Normalize(); var u = Vector3.Cross(facing, Mathf.Abs(facing.y) > .9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(facing, u);
            for (var i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Tri(centre, centre + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius, centre + (u * Mathf.Cos(b) + v * Mathf.Sin(b)) * radius);
            }
        }

        public void Ball(Vector3 centre, Vector3 radius, int sides = 10, int rows = 7)
        {
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2f / sides, b = -Mathf.PI * .5f + j * Mathf.PI / rows;
                return centre + new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * radius.x, Mathf.Sin(b) * radius.y, Mathf.Sin(a) * Mathf.Cos(b) * radius.z);
            }
            for (var i = 0; i < sides; i++) for (var j = 0; j < rows; j++)
            {
                if (j > 0) Out(P(i, j), P(i + 1, j + 1), P(i + 1, j), centre);
                if (j < rows - 1) Out(P(i, j), P(i, j + 1), P(i + 1, j + 1), centre);
            }
        }

        // One slice of a strip: a, b, c, d go round the cross-section.
        public void Slice(Vector3[] near, Vector3[] far)
        {
            var middle = (near[0] + near[2] + far[0] + far[2]) * .25f;
            for (var i = 0; i < 4; i++) { var j = (i + 1) % 4; Out(near[i], near[j], far[j], middle); Out(near[i], far[j], far[i], middle); }
        }

        public GameObject Build(string name, Material material, Transform parent, bool solid = false, bool shadow = true)
        {
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetTriangles(corners, 0); mesh.RecalculateBounds();
            var made = new GameObject(name); made.transform.SetParent(parent, false);
            made.AddComponent<MeshFilter>().sharedMesh = mesh;
            var view = made.AddComponent<MeshRenderer>(); view.sharedMaterial = material;
            view.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (solid) made.AddComponent<MeshCollider>().sharedMesh = mesh;
            return made;
        }
    }
}
