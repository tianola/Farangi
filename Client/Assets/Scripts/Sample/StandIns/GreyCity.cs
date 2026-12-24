using System.Collections.Generic;
using StorybookFarm.Protocol;
using StorybookFarm.Protocol.Sample;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StorybookFarm.Client.Sample
{
    // Stand-in until task 2: land, roads, buildings and cars as plain shapes at their true places.
    public sealed class GreyCity : ICityView
    {
        public static readonly Color Pale = new Color(.72f, .72f, .7f);
        private const float Cell = 4f, Tile = 100f;
        // The old meadow covers the valley, so the new land starts where its flat part ends.
        private const float LandEast = -200f;
        private static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly Transform root;
        private readonly Dictionary<string, Transform> movers = new Dictionary<string, Transform>();
        private readonly HashSet<string> seen = new HashSet<string>();
        private readonly List<string> gone = new List<string>();
        private readonly Transform pickup;

        public GreyCity(Transform parent)
        {
            root = new GameObject("Sample stand-ins").transform;
            root.SetParent(parent, false);
            for (var x = LayoutData.MinX; x < LandEast; x += Tile)
                for (var z = LayoutData.MinZ; z < LayoutData.MaxZ; z += Tile)
                    Surface("Land", x, z, new Color(.46f, .48f, .42f));
            foreach (var road in LayoutData.Roads) Road(road);
            var water = Box("Water", root, new Vector3(700f, .1f, 700f), new Color(.35f, .45f, .52f));
            water.position = new Vector3(-700f, -.4f, 0f);
            foreach (var building in LayoutData.Buildings)
            {
                var box = Box(building.Id, root,
                    new Vector3(building.HalfX * 2f, building.Height, building.HalfZ * 2f), Pale);
                box.position = new Vector3(building.X, Ground.At(building.X, building.Z) + building.Height * .5f, building.Z);
            }
            CameraObstacles.Register(root);
            pickup = Car("Pickup stand-in", new Color(.35f, .45f, .35f));
        }

        public void Show(FarmSnapshot farm, float dt)
        {
            var car = SampleClient.Pickup(farm);
            pickup.gameObject.SetActive(car != null);
            if (car != null) Park(pickup, car.x, car.z, car.yaw, dt);
            seen.Clear();
            if (farm.movers != null)
                foreach (var mover in farm.movers)
                {
                    seen.Add(mover.id);
                    if (!movers.TryGetValue(mover.id, out var box))
                        movers[mover.id] = box = Car(mover.id, new Color(.5f, .42f, .4f));
                    Park(box, mover.x, mover.z, mover.yaw, dt);
                }
            gone.Clear();
            foreach (var id in movers.Keys) if (!seen.Contains(id)) gone.Add(id);
            foreach (var id in gone) { Object.Destroy(movers[id].gameObject); movers.Remove(id); }
        }

        private static void Park(Transform car, float x, float z, float yaw, float dt)
        {
            var want = new Vector3(x, Ground.At(x, z), z);
            var far = (car.position - want).sqrMagnitude > 100f;
            var ease = far ? 1f : 1f - Mathf.Exp(-9f * dt);
            car.SetPositionAndRotation(Vector3.Lerp(car.position, want, ease),
                Quaternion.Slerp(car.rotation, Quaternion.Euler(0f, yaw, 0f), ease));
        }

        private Transform Car(string name, Color color)
        {
            var car = new GameObject(name).transform;
            car.SetParent(root, false);
            var body = Box("Body", car, new Vector3(1.8f, .8f, 4.6f), color);
            body.localPosition = new Vector3(0f, .8f, 0f);
            var cab = Box("Cab", car, new Vector3(1.6f, .7f, 1.6f), color);
            cab.localPosition = new Vector3(0f, 1.5f, .3f);
            return car;
        }

        private void Surface(string name, float west, float south, Color color)
        {
            var side = (int)(Tile / Cell) + 1;
            var points = new Vector3[side * side];
            for (var row = 0; row < side; row++)
                for (var column = 0; column < side; column++)
                {
                    float x = west + column * Cell, z = south + row * Cell;
                    points[row * side + column] = new Vector3(x, Ground.At(x, z), z);
                }
            Mesh(name, points, Grid(side, side), color);
        }

        private void Road(Road road)
        {
            var a = LayoutData.Nodes[road.A];
            var b = LayoutData.Nodes[road.B];
            var along = new Vector2(b.X - a.X, b.Z - a.Z);
            var steps = Mathf.Max(1, Mathf.CeilToInt(along.magnitude / Ground.Step));
            var half = LayoutData.RoadKinds[road.Kind].Width * .5f;
            var side = new Vector2(along.y, -along.x).normalized * half;
            var points = new Vector3[(steps + 1) * 3];
            for (var i = 0; i <= steps; i++)
                for (var lane = 0; lane < 3; lane++)
                {
                    var at = new Vector2(a.X, a.Z) + along * (i / (float)steps) + side * (1 - lane);
                    points[i * 3 + lane] = new Vector3(at.x, Ground.At(at.x, at.y) + .06f, at.y);
                }
            Mesh("Road", points, Grid(3, steps + 1), new Color(.3f, .3f, .31f));
        }

        private static int[] Grid(int columns, int rows)
        {
            var triangles = new int[(columns - 1) * (rows - 1) * 6];
            var t = 0;
            for (var row = 0; row < rows - 1; row++)
                for (var column = 0; column < columns - 1; column++)
                {
                    var v = row * columns + column;
                    triangles[t++] = v; triangles[t++] = v + columns; triangles[t++] = v + 1;
                    triangles[t++] = v + 1; triangles[t++] = v + columns; triangles[t++] = v + columns + 1;
                }
            return triangles;
        }

        private void Mesh(string name, Vector3[] points, int[] triangles, Color color)
        {
            var mesh = new Mesh { name = name, vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
            {
                System.Array.Reverse(triangles);
                mesh.triangles = triangles;
                mesh.RecalculateNormals();
            }
            var holder = new GameObject(name);
            holder.transform.SetParent(root, false);
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            holder.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
        }

        public static Transform Box(string name, Transform parent, Vector3 size, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            StorybookPalette.DestroyNow(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return box.transform;
        }

        private static Material Paint(Color color)
        {
            if (materials.TryGetValue(color, out var material) && material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .1f);
            return materials[color] = material;
        }
    }
}
