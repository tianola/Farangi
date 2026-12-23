using NUnit.Framework;
using StorybookFarm.Protocol;
using UnityEngine;

namespace StorybookFarm.Client.Tests
{
    public sealed class EnemyViewTests
    {
        [Test] public void ScheduledNpcAndWildlifeFollowTheirAuthoritativeStates()
        {
            var root = new GameObject("Actor view regression");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var palette = new StorybookPalette(shader);
            var shapes = new FarmShapes(root.transform);
            var models = new ModelLibrary(shader, palette);
            var markers = new MarkerKit(Shader.Find("Universal Render Pipeline/Unlit") ?? shader);
            try
            {
                var view = new GameplayView(shapes, palette, root.transform, models, markers);
                var npc = new NpcSnapshot { id = "review", role = "Farmer", x = 5, z = 6,
                    hasQuest = true, questId = "review-quest", posture = "working" };
                var animal = new WildlifeSnapshot { id = 0, kind = "deer", x = 10, z = 10 };
                var farm = new FarmSnapshot { npcs = new[] { npc }, wildlife = new[] { animal } };
                view.Apply(farm, null);
                var villager = root.transform.Find("Gameplay markers/NPC review");
                var critter = root.transform.Find("Gameplay markers/Wildlife 0 deer");
                Assert.That(villager.Find("Bedroll").gameObject.activeSelf, Is.False);
                npc.x = 8; npc.z = 9; npc.posture = "asleep";
                animal.x = 14; animal.z = 12; animal.posture = "resting";
                view.Apply(farm, null);
                for (int i = 0; i < 40; i++) view.Tick(.05f, Vector2.zero, false, null);
                Assert.That(villager.position, Is.EqualTo(new Vector3(8, 0, 9)));
                Assert.That(villager.Find("Bedroll").gameObject.activeSelf, Is.True);
                Assert.That(villager.Find("Halo").gameObject.activeSelf, Is.False);
                Assert.That(critter.position.x, Is.EqualTo(14).Within(.05f));
                Assert.That(critter.position.z, Is.EqualTo(12).Within(.05f));
                Assert.That(critter.Find("Body").localPosition.y, Is.EqualTo(0));
                npc.posture = "working"; animal.posture = "grazing";
                view.Apply(farm, null);
                Assert.That(villager.Find("Bedroll").gameObject.activeSelf, Is.False);
                Assert.That(villager.Find("Halo").gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
                markers.Dispose(); models.Dispose(); shapes.Dispose(); palette.Dispose();
            }
        }

        [Test] public void EnemyFollowsSnapshotsAndTheAttackWarningFollowsTheEnemy()
        {
            var root = new GameObject("Enemy view regression");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var palette = new StorybookPalette(shader);
            var shapes = new FarmShapes(root.transform);
            var models = new ModelLibrary(shader, palette);
            var markers = new MarkerKit(Shader.Find("Universal Render Pipeline/Unlit") ?? shader);
            try
            {
                var view = new GameplayView(shapes, palette, root.transform, models, markers);
                var enemy = new EnemySnapshot { id = 0, kind = "wolf", x = 10, z = 10,
                    alive = true, health = 30, maxHealth = 30, state = "chasing", attackRadius = 1.7f };
                var farm = new FarmSnapshot { enemies = new[] { enemy } };
                view.Apply(farm, null);
                var drawn = root.transform.Find("Gameplay markers/Enemy 0 wolf");
                Assert.That(drawn, Is.Not.Null);
                enemy.x = 14; enemy.z = 12; enemy.attackAtUnixMs = 10000;
                view.Apply(farm, null);
                for (int i = 0; i < 30; i++) view.Tick(.05f, Vector2.zero, false, null);
                Assert.That(drawn.position.x, Is.EqualTo(14).Within(.05f));
                Assert.That(drawn.position.z, Is.EqualTo(12).Within(.05f));
                Assert.That(Vector3.Dot(drawn.forward, new Vector3(4, 0, 2).normalized), Is.GreaterThan(.95f));
                var halo = drawn.Find("Halo");
                Assert.That(halo.localPosition.y - .04f, Is.GreaterThan(OpenWorldView.RegionTop),
                    "Even the lowest point of the beast's bob must leave the warning above region ground.");
                foreach (var normal in halo.GetComponent<MeshFilter>().sharedMesh.normals)
                    Assert.That(normal.y, Is.GreaterThan(.99f), "Ground warnings must face the camera above the ground.");
                Assert.That(halo.gameObject.activeSelf, Is.True);
                Assert.That(Vector2.Distance(new Vector2(halo.position.x, halo.position.z), new Vector2(14, 12)),
                    Is.LessThan(.05f));
                enemy.attackAtUnixMs = 0;
                view.Apply(farm, null);
                Assert.That(halo.gameObject.activeSelf, Is.False);
                enemy.alive = false;
                view.Apply(farm, null);
                Assert.That(drawn.gameObject.activeSelf, Is.False);
                enemy.alive = true; enemy.x = 30; enemy.z = 40;
                view.Apply(farm, null);
                Assert.That(drawn.position, Is.EqualTo(new Vector3(30, 0, 40)));
            }
            finally
            {
                Object.DestroyImmediate(root);
                markers.Dispose(); models.Dispose(); shapes.Dispose(); palette.Dispose();
            }
        }
    }
}
