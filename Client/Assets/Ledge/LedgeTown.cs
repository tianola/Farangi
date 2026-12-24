using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    // What moves without you: people on the bridges, the cabin, birds, smoke from the chimneys.
    public sealed class LedgeTown : MonoBehaviour
    {
        public Transform Cabin; public Material Puff, Bird; public Mesh[] Steps; public Material[] StepMaterials; public Vector3[] Chimneys; public Vector4[] Bridges;
        // A bridge is two points: xyz of each end, and how far it sags in w of the first.

        private sealed class Walker { public Transform Body; public MeshFilter Mesh; public int Bridge; public float At, Speed, Phase; }
        private readonly List<Walker> walkers = new List<Walker>(); private readonly List<(Transform body, Transform left, Transform right, Vector3 centre, float radius, float speed, float phase)> birds = new List<(Transform, Transform, Transform, Vector3, float, float, float)>(); private Vector3 cabinFrom, cabinTo; private float ride = .22f; private int way = 1; private float rest;

        private void Start()
        {
            var random = new System.Random(3); float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (var i = 0; i < Bridges.Length / 2; i++) for (var k = 0; k < 3; k++)
                {
                    var body = new GameObject("Walker").transform; body.SetParent(transform, false); var mesh = body.gameObject.AddComponent<MeshFilter>(); var draw = body.gameObject.AddComponent<MeshRenderer>(); draw.sharedMaterials = StepMaterials; draw.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; body.localScale = Vector3.one * R(.96f, 1.08f);
                    walkers.Add(new Walker { Body = body, Mesh = mesh, Bridge = i, At = R(0f, 1f), Speed = R(.7f, 1.15f) * (k == 1 ? -1f : 1f), Phase = R(0f, 8f) });
                }
            var wing = new Mesh { name = "Wing", vertices = new[] { new Vector3(0f, 0f, .10f), new Vector3(0f, 0f, -.09f), new Vector3(.30f, .03f, -.02f), new Vector3(.58f, 0f, -.14f) }, triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2, 0, 3, 2, 0, 2, 3 } }; wing.RecalculateNormals(); wing.RecalculateBounds();
            for (var i = 0; i < 13; i++)
            {
                var body = new GameObject("Bird").transform; body.SetParent(transform, false); Transform Wing(float side) { var w = new GameObject("Wing").transform; w.SetParent(body, false); w.localScale = new Vector3(side, 1f, 1f); w.gameObject.AddComponent<MeshFilter>().sharedMesh = wing; w.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Bird; return w; }
                birds.Add((body, Wing(1f), Wing(-1f), new Vector3(R(-16f, 16f), R(-9f, 12f), R(13f, 21f)), R(5f, 13f), R(.28f, .5f) * (i % 3 == 0 ? -1f : 1f), R(0f, 6.28f)));
            }
            foreach (var at in Chimneys) Smoke(at, random);
            cabinFrom = new Vector3(-52f, 13.5f, 13f); cabinTo = new Vector3(52f, 6.2f, 17.5f); Wire(cabinFrom + Vector3.up * .06f, cabinTo + Vector3.up * .06f, .025f); Wire(cabinFrom + new Vector3(0f, .06f, 1.6f), cabinTo + new Vector3(0f, .06f, 1.6f), .025f);
        }

        private void Wire(Vector3 a, Vector3 b, float thick)
        {
            var line = new GameObject("Cable").AddComponent<LineRenderer>(); line.transform.SetParent(transform, false); line.sharedMaterial = Bird; line.widthMultiplier = thick * 2f; line.positionCount = 25; for (var i = 0; i < 25; i++) line.SetPosition(i, Along(a, b, i / 24f, 1.6f));
        }

        private static Vector3 Along(Vector3 a, Vector3 b, float t, float sag) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));

        public ParticleSystem Puffs(string name, Vector3 at, Transform parent, float rate, float life, float size, float grow, Color colour, Vector3 speed, float spread, float glow = 0f)
        {
            var p = new GameObject(name).AddComponent<ParticleSystem>(); p.transform.SetParent(parent != null ? parent : transform, false); if (parent == null) p.transform.position = at; else p.transform.localPosition = at; p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.startLifetime = new ParticleSystem.MinMaxCurve(life * .8f, life * 1.2f); main.startSize = new ParticleSystem.MinMaxCurve(size * .75f, size * 1.25f); main.startSpeed = 0f; main.startColor = colour; main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 160; main.prewarm = false;
            var emit = p.emission; emit.rateOverTime = rate; var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = spread;
            var move = p.velocityOverLifetime; move.enabled = true; move.space = ParticleSystemSimulationSpace.World; move.x = new ParticleSystem.MinMaxCurve(speed.x * .7f, speed.x * 1.3f); move.y = new ParticleSystem.MinMaxCurve(speed.y * .8f, speed.y * 1.2f); move.z = new ParticleSystem.MinMaxCurve(speed.z * .7f, speed.z * 1.3f);
            var turn = p.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-.35f, .35f); var noise = p.noise; noise.enabled = true; noise.strength = speed.magnitude * .35f; noise.frequency = .5f / Mathf.Max(.2f, size * 3f);
            var big = p.sizeOverLifetime; big.enabled = true; big.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f / grow, 1f, 1f)); main.startSizeMultiplier = size * grow;
            var fade = p.colorOverLifetime; fade.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .16f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0f, 1f) }); fade.color = g;
            var draw = p.GetComponent<ParticleSystemRenderer>(); draw.sharedMaterial = glow > 0f ? Hot(glow) : Puff; draw.sortMode = ParticleSystemSortMode.Distance; draw.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return p;
        }

        private Material hot; private Material Hot(float glow) { if (hot != null) return hot; hot = new Material(Puff); hot.SetFloat("_Glow", glow); hot.SetFloat("_Dst", 1f); hot.SetFloat("_Soft", 30f); return hot; }

        private void Smoke(Vector3 at, System.Random random) { var p = Puffs("Chimney smoke", at, null, 2.2f, 9f, .5f, 4.5f, new Color(.55f, .56f, .58f, .45f), new Vector3(-.55f, .85f, .1f), .06f); var main = p.main; main.prewarm = true; p.randomSeed = (uint)random.Next(); p.Play(); }

        private void Update()
        {
            var t = Time.time;
            foreach (var w in walkers)
            {
                Vector3 a = Bridges[w.Bridge * 2], b = Bridges[w.Bridge * 2 + 1]; var sag = Bridges[w.Bridge * 2].w; var far = Vector3.Distance(a, b); w.At += Time.deltaTime * w.Speed / far; if (w.At > 1f || w.At < 0f) { w.Speed = -w.Speed; w.At = Mathf.Clamp01(w.At); }
                var here = Along(a, b, w.At, sag); var ahead = Along(a, b, w.At + .01f * Mathf.Sign(w.Speed), sag) - here; ahead.y = 0f; w.Body.SetPositionAndRotation(here + Vector3.Cross(Vector3.up, ahead.normalized) * .28f, Quaternion.LookRotation(ahead)); w.Mesh.sharedMesh = Steps[(int)(t * Mathf.Abs(w.Speed) * 6.4f + w.Phase) % Steps.Length];
            }
            foreach (var (body, left, right, centre, radius, speed, phase) in birds)
            {
                var a = t * speed + phase; var at = centre + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a * 1.7f) * 1.6f, Mathf.Sin(a) * radius * .45f); body.rotation = Quaternion.LookRotation(at - body.position + Vector3.forward * 1e-4f) * Quaternion.Euler(0f, 0f, speed > 0f ? 22f : -22f); body.position = at; var flap = Mathf.Sin(t * 9f + phase * 5f) * (Mathf.Sin(t * .7f + phase) > .1f ? 34f : 4f) + 8f; left.localRotation = Quaternion.Euler(0f, 0f, flap); right.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
            if (Cabin == null) return; if (rest > 0f) rest -= Time.deltaTime; else { ride += way * Time.deltaTime * .021f; if (ride > 1f || ride < 0f) { way = -way; ride = Mathf.Clamp01(ride); rest = 7f; } }
            Cabin.SetPositionAndRotation(Along(cabinFrom, cabinTo, ride, 1.6f), Quaternion.Euler(Mathf.Sin(t * .9f) * 1.6f, -2.5f, Mathf.Sin(t * .63f) * 1.1f));
        }
    }
}
