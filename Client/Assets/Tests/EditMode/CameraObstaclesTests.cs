using NUnit.Framework;
using StorybookFarm.Client.World;
using UnityEngine;

namespace StorybookFarm.Client.Tests
{
    public sealed class CameraObstaclesTests
    {
        [Test] public void EnclosedSubjectsDoNotCollapseTheCameraOntoItsLookTarget()
        {
            var enclosure = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                enclosure.transform.localScale = Vector3.one * 8;
                Object.DestroyImmediate(enclosure.GetComponent<BoxCollider>());
                CameraObstacles.Register(enclosure.transform);
                Physics.SyncTransforms();
                var desired = new Vector3(0, 0, -10);
                var resolved = CameraObstacles.ClearView(Vector3.zero, desired);
                Assert.That(resolved, Is.EqualTo(desired),
                    "With no clear pose available, preserve framing rather than entering the avatar.");
            }
            finally { Object.DestroyImmediate(enclosure); }
        }

        [Test] public void TheLateBuiltCoopBlocksTheCameraButItsMovingHensDoNot()
        {
            var root = new GameObject("Farm camera regression");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var palette = new StorybookPalette(shader);
            var shapes = new FarmShapes(root.transform);
            var models = new ModelLibrary(shader, palette);
            try
            {
                new FarmWorld(shapes, palette, root.transform, models);
                var roof = root.transform.Find("Chicken yard/Coop roof");
                Assert.That(roof.GetComponent<MeshCollider>(), Is.Not.Null);
                Assert.That(roof.gameObject.layer, Is.EqualTo(CameraObstacles.Layer));
                var hen = root.transform.Find("Chicken yard/Hen 0");
                Assert.That(hen.GetComponentsInChildren<MeshCollider>(), Is.Empty);
                Physics.SyncTransforms();
                var subject = new Vector3(5.73f, 1.8f, -2.91f);
                var desired = new Vector3(6, 9.5f, -14.6f);
                var resolved = CameraObstacles.ClearView(subject, desired);
                var previous = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true;
                var line = desired - subject;
                Physics.SphereCast(subject, CameraObstacles.Clearance, line.normalized, out var diagnostic,
                    line.magnitude, 1 << CameraObstacles.Layer);
                Physics.queriesHitBackfaces = previous;
                Assert.That(Vector3.Distance(subject, resolved), Is.GreaterThan(10f),
                    "Market view: " + diagnostic.collider?.name + " point=" + diagnostic.point + " distance=" + diagnostic.distance);
                Assert.That(resolved.y, Is.InRange(subject.y + 1f, desired.y), "A view is available below the market awning.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                models.Dispose(); shapes.Dispose(); palette.Dispose();
            }
        }

        [Test] public void AOneSidedScenerySurfaceBlocksTheViewFromEitherSide()
        {
            var mesh = new Mesh();
            var wall = new GameObject("One sided roof", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                mesh.vertices = new[] { new Vector3(-20,-2,-4), new Vector3(20,-2,-4),
                    new Vector3(20,2,-4), new Vector3(-20,2,-4) };
                mesh.triangles = new[] { 0,1,2,0,2,3 };
                mesh.RecalculateBounds();
                wall.GetComponent<MeshFilter>().sharedMesh = mesh;
                CameraObstacles.Register(wall.transform);
                Physics.SyncTransforms();
                var previous = Physics.queriesHitBackfaces;
                Assert.That(CameraObstacles.ClearView(Vector3.zero, new Vector3(0,0,-10)),
                    Is.Not.EqualTo(new Vector3(0,0,-10)));
                Assert.That(CameraObstacles.ClearView(new Vector3(0,0,-10), Vector3.zero),
                    Is.Not.EqualTo(Vector3.zero));
                Assert.That(Physics.queriesHitBackfaces, Is.EqualTo(previous));
            }
            finally { Object.DestroyImmediate(wall); Object.DestroyImmediate(mesh); }
        }

        [Test] public void SceneryBetweenSubjectAndCameraPullsTheCameraInAndUnrelatedObjectsDoNot()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position = new Vector3(0, 1, -4);
                wall.transform.localScale = new Vector3(20, 4, 1);
                Object.DestroyImmediate(wall.GetComponent<BoxCollider>());
                var subject = new Vector3(0, 1, 0);
                var camera = new Vector3(0, 1, -10);
                Physics.SyncTransforms();
                Assert.That(CameraObstacles.ClearView(subject, camera), Is.EqualTo(camera));
                CameraObstacles.Register(wall.transform);
                Physics.SyncTransforms();
                var resolved = CameraObstacles.ClearView(subject, camera);
                Assert.That(Vector3.Distance(subject, resolved), Is.GreaterThanOrEqualTo(10f - .0001f));
                Assert.That(Physics.Linecast(subject, resolved, 1 << CameraObstacles.Layer), Is.False);
                wall.transform.position = new Vector3(20, 1, -4);
                Physics.SyncTransforms();
                Assert.That(CameraObstacles.ClearView(subject, camera), Is.EqualTo(camera));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        // Legs inside a stump hid the farmer from every angle, so the camera stayed behind the wall.
        [Test] public void LegsInsideAStumpDoNotStopTheSearchForTheHead()
        {
            var stump = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                foreach (var part in new[] { stump, wall }) Object.DestroyImmediate(part.GetComponent<BoxCollider>());
                stump.transform.position = new Vector3(0, .5f, 0);
                stump.transform.localScale = new Vector3(1.6f, 1f, 1.6f);
                wall.transform.position = new Vector3(0, 6f, -6f);
                wall.transform.localScale = new Vector3(3f, 6f, 1f);
                CameraObstacles.Register(stump.transform);
                CameraObstacles.Register(wall.transform);
                Physics.SyncTransforms();
                var head = new Vector3(0, 1.8f, 0);
                var camera = new Vector3(0, 9.5f, -11.6f);
                Assert.That(Physics.Linecast(head, camera, 1 << CameraObstacles.Layer), Is.True);
                var pose = CameraObstacles.ClearView(head, camera);
                Assert.That(Physics.Linecast(head, pose, 1 << CameraObstacles.Layer), Is.False);
            }
            finally { Object.DestroyImmediate(stump); Object.DestroyImmediate(wall); }
        }

        // The route of -highlandsPlaytest in the seeded valley, stump and all.
        [Test] public void TheHeadIsInViewAlongTheHighlandsRouteAndTreesAreNotWalls()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var root = new GameObject("Highlands route");
            var palette = new StorybookPalette(lit);
            var shapes = new FarmShapes(root.transform);
            var models = new ModelLibrary(lit, palette);
            try
            {
                Assert.That(palette.Leaf.shader, Is.EqualTo(SightLine.Shader));
                Assert.That(SightLine.Shader.isSupported, Is.True);
                var world = new OpenWorldView(shapes, palette, root.transform, 341446286, models);
                for (var z = -150f; z >= -200f; z -= 1f)
                {
                    world.Tick(new Vector2(-7.5f, z), 0f);
                    Physics.SyncTransforms();
                    var head = new Vector3(-7.5f, 1.8f, z);
                    var pose = CameraObstacles.ClearView(head, new Vector3(-7.5f, 9.5f, z - 11.6f));
                    Assert.That(Physics.Linecast(pose, head, out var hit, 1 << CameraObstacles.Layer), Is.False,
                        "hidden at z " + z + " by " + (hit.collider == null ? "" : hit.collider.name));
                }
                foreach (var collider in root.GetComponentsInChildren<MeshCollider>())
                    Assert.That(SightLine.SeesThrough(collider.GetComponent<Renderer>()), Is.False, collider.name);
            }
            finally
            {
                Object.DestroyImmediate(root);
                models.Dispose(); shapes.Dispose(); palette.Dispose();
            }
        }
    }
}
