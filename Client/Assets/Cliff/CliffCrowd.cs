using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // Cardboard people. They only look, and they only move while nobody is looking at them.
    public sealed class CliffCrowd : MonoBehaviour
    {
        private const float Height = 1.92f, Closest = 2.6f;
        private sealed class Card { public Transform View; public float Along, Side, Fallen, Yaw; public bool Down; }
        private Material[] skins; private readonly List<Card> cards = new List<Card>(); private readonly Plane[] planes = new Plane[6];
        private readonly Queue<(float at, Vector3 place, float yaw)> steps = new Queue<(float, Vector3, float)>(); private Transform echo;
        public System.Action<Vector3> Fell;

        public static CliffCrowd Make(CliffWorld world)
        {
            var made = new GameObject("Cardboard people").AddComponent<CliffCrowd>(); made.transform.SetParent(world.Root, false);
            var random = new System.Random(412); var each = new[] { 3, 8, 15, 22 };
            var mesh = new Mesh { name = "Card" }; var w = Height * 240f / 520f * .5f;
            mesh.SetVertices(new[] { new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(w, Height, 0f), new Vector3(-w, Height, 0f) }); mesh.SetUVs(0, new[] { new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var skins = made.skins = new Material[7]; for (var i = 0; i < 7; i++) { skins[i] = new Material(world.Card); skins[i].SetTexture("_BaseMap", Resources.Load<Texture2D>("Cliff/person" + i)); }
            for (var level = 0; level < 4; level++) for (var i = 0; i < each[level]; i++)
            {
                var view = new GameObject("Cardboard person"); view.transform.SetParent(made.transform, false); view.AddComponent<MeshFilter>().sharedMesh = mesh; view.AddComponent<MeshRenderer>().sharedMaterial = skins[cardSkin(i, level)];
                var z = 12f + (i + (float)random.NextDouble()) * 165f / each[level]; if (level == 0 && z > 50f && z < 78f) z += 34f;
                var s = CliffRoad.Street(level, z);
                made.cards.Add(new Card { View = view.transform, Along = s, Side = random.Next(2) == 0 ? -3.4f : 3.3f });
            }
            int cardSkin(int i, int level) => (i + level * 3) % 7;
            made.echo = world.Person("Echo", Vector3.zero, 0f, world.Darker); made.echo.gameObject.SetActive(false);
            return made;
        }

        public void Shade(float bright) { foreach (var skin in skins) skin.SetColor("_BaseColor", new Color(bright, bright, bright)); }

        public void Tick(Camera eye, Vector3 player, float yaw, bool driving, Vector3 truck, float dt)
        {
            GeometryUtility.CalculateFrustumPlanes(eye, planes);
            foreach (var card in cards)
            {
                var at = CliffRoad.At(card.Along, card.Side); var to = player - at; var far = to.magnitude;
                if (far > 90f) { if (card.Down && far > 110f) { card.Down = false; card.Fallen = 0f; } card.View.gameObject.SetActive(far < 130f); }
                else
                {
                    card.View.gameObject.SetActive(true); var seen = GeometryUtility.TestPlanesAABB(planes, new Bounds(at + Vector3.up, new Vector3(1f, 2f, 1f)));
                    if (!card.Down)
                    {
                        if (!seen) card.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                        if (!seen && !driving && far > Closest && far < 40f && Mathf.Abs(to.y) < 3f)
                        {
                            var s = CliffRoad.Nearest(player, out var side, card.Along, 45f); var step = (.35f + CliffRoad.Depth(at.y)) * dt;
                            card.Along = Mathf.MoveTowards(card.Along, s, step); card.Side = Mathf.MoveTowards(card.Side, Mathf.Clamp(side, -3.4f, 3.3f), step * .4f);
                        }
                        if (far < .75f && !driving || (truck - at).sqrMagnitude < 5f) { card.Down = true; Fell?.Invoke(at); }
                    }
                    else card.Fallen = Mathf.Min(1f, card.Fallen + dt * (1.2f + card.Fallen * 4f));
                }
                card.View.SetPositionAndRotation(CliffRoad.At(card.Along, card.Side) + Vector3.up * .02f, Quaternion.Euler(0f, card.Yaw, 0f) * Quaternion.Euler(-88f * card.Fallen * card.Fallen, 0f, 0f));
            }
            // from the deep street down, what you did seven seconds ago is done again behind you
            steps.Enqueue((Time.time, player, yaw)); var show = false;
            while (steps.Count > 0 && Time.time - steps.Peek().at > 7f) { var step = steps.Dequeue(); echo.SetPositionAndRotation(step.place, Quaternion.Euler(0f, step.yaw, 0f)); show = true; }
            if (show) echo.gameObject.SetActive(!driving && player.y < -CliffRoad.Drop * 1.6f && echo.position.y < -CliffRoad.Drop * 1.6f && (echo.position - player).sqrMagnitude > 4f);
        }
    }
}
