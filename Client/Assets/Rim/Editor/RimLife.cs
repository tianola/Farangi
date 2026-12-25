using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Rim
{
    // Everything that moves: the courier, the creature, the paper people, the telephone, small lights, beams and water.
    public static partial class RimBuild
    {
        private static Dictionary<string, Transform> Body(string actor, Transform root, JsonNode joints, Func<string, string> under)
        {
            var made = new Dictionary<string, Transform>(); foreach (var j in joints.Map) made[j.Key] = Put(actor + "@" + j.Key, root, new Vector3(j.Value[0].F, j.Value[1].F, j.Value[2].F), true, j.Key).transform; foreach (var j in joints.Map) { var p = under(j.Key); if (p != null) made[j.Key].SetParent(made[p], true); } return made;
        }

        internal static RimCourier Hero(JsonNode info)
        {
            var hero = new GameObject("Courier").AddComponent<RimCourier>(); var body = new GameObject("Body").transform; body.SetParent(hero.transform, false); var a = Body("hero", hero.transform, info["actors"]["hero"], k => null); foreach (var k in new[] { "coat", "head", "scarf", "basket", "armL", "armR" }) a[k].SetParent(body, true);
            hero.Body = body; hero.Coat = a["coat"]; hero.Head = a["head"]; hero.Scarf = a["scarf"]; a["scarf"].localPosition += new Vector3(0f, -.035f, -.012f); hero.Basket = a["basket"]; hero.ArmL = a["armL"]; hero.ArmR = a["armR"]; hero.LegL = a["legL"]; hero.LegR = a["legR"]; hero.Lamp = a["lamp"]; var flame = new GameObject("Flame").AddComponent<Light>(); flame.transform.SetParent(a["lamp"], false); flame.transform.localPosition = new Vector3(0f, -.14f, .306f); flame.type = LightType.Point; flame.color = new Color(1f, .72f, .42f); flame.range = 7.5f; flame.intensity = 3.2f; flame.shadows = LightShadows.Soft; flame.shadowStrength = .85f; flame.shadowNearPlane = .16f; hero.Flame = flame; var fill = new GameObject("Soft light behind").AddComponent<Light>(); fill.transform.SetParent(hero.transform, false); fill.transform.localPosition = new Vector3(-.7f, 1.75f, -1.5f); fill.type = LightType.Point; fill.color = new Color(.80f, .90f, .86f); fill.range = 2.9f; fill.intensity = 1.9f; a["lamp"].GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; return hero;
        }

        internal static RimCreature Creature(JsonNode info)
        {
            var c = new GameObject("Creature").AddComponent<RimCreature>(); var b = Body("creature", c.transform, info["actors"]["creature"], k => k.StartsWith("foot") || k == "body" ? null : "body"); c.Body = b["body"]; c.EarL = b["earL"]; c.EarR = b["earR"]; c.FootL = b["footL"]; c.FootR = b["footR"]; c.EyeL = b["eyeL"]; c.EyeR = b["eyeR"]; c.PupilL = b["pupilL"]; c.PupilR = b["pupilR"]; c.Tail = b["tail"]; return c;
        }

        private static void Life(RimGame game, JsonNode info, JsonNode spots, Transform world)
        {
            float[] Floats(string f) { var b = File.ReadAllBytes(Path.Combine(Raw, f)); var r = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, r, 0, b.Length); return r; }
            var w = info["walk"]; game.Walk = new RimWalk { X0 = w["x0"].F, Z0 = w["y0"].F, Step = w["step"].F, Nx = (int)w["nx"].F, Nz = (int)w["ny"].F, Height = Floats("walk_height.bin"), Open = File.ReadAllBytes(Path.Combine(Raw, "walk_ok.bin")).Select(v => v != 0).ToArray() };
            var s = info["solid"]; var lo = s["lo"]; int nx = (int)s["n"][0].F, ny = (int)s["n"][1].F, nz = (int)s["n"][2].F; var half = File.ReadAllBytes(Path.Combine(Raw, "solid.bin")); game.Rock = new RimRock { Low = new Vector3(lo[0].F, lo[1].F, lo[2].F), Nx = nx, Ny = ny, Nz = nz, Step = s["step"].F, Far = Enumerable.Range(0, nx * ny * nz).Select(i => Mathf.HalfToFloat(BitConverter.ToUInt16(half, i * 2))).ToArray(), };
            // The grid is written x, depth, height; the reader here wants x, height, depth.
            var turned = new float[nx * ny * nz]; for (var i = 0; i < nx; i++) for (var j = 0; j < ny; j++) for (var k = 0; k < nz; k++) turned[(i * nz + k) * ny + j] = game.Rock.Far[(i * ny + j) * nz + k]; game.Rock.Far = turned; game.Rock.Ny = nz; game.Rock.Nz = ny; game.Rock.Low = new Vector3(lo[0].F, lo[2].F, lo[1].F);

            var hero = Hero(info); game.Air.Lamps = new[] { hero.Flame }.Concat(game.Air.Lamps).ToArray(); game.Lamp = 0; game.Hero = hero; game.Air.Courier = hero.transform;
            var start = new Vector3(.25f, 0f, -.6f); start.y = game.Walk.Ground(start.x, start.z); hero.transform.position = start; game.Start_ = start;

            var c = Creature(info); var cp = new Vector3(-.75f, 0f, .55f); cp.y = game.Walk.Ground(cp.x, cp.z); c.transform.SetPositionAndRotation(cp, Quaternion.Euler(0f, 200f, 0f)); game.Friend = c;

            var people = new List<RimPerson>(); RimPerson Paper(int k, Vector3 at, Vector3 look, float size = 1f, Vector3[] places = null) { var o = Put("paper@" + k, world, at, true, "Paper " + k); var d = look - at; d.y = 0f; o.transform.rotation = Quaternion.LookRotation(d); o.transform.localScale = Vector3.one * size; var p = o.AddComponent<RimPerson>(); p.Places = places ?? new Vector3[0]; p.Card = o.GetComponent<Renderer>(); people.Add(p); return p; }
            var walk = spots["people"].List.Select(At).ToArray(); Paper(1, walk[0], start, .92f, walk); Paper(4, At(spots["child"]), start); var watch = spots["watch"].List.Select(At).ToArray(); var who = new[] { 0, 5, 2, 4, 6, 3, 1 }; for (var i = 0; i < 7; i++) { var q = watch[3 + i]; Paper(who[i], q + new Vector3(.25f * Mathf.Sin(i * 5f), -.05f, -.35f), new Vector3(0f, 0f, 0f), 1.15f); } game.People = people.ToArray(); Debug.Log("[Rim] watchers at " + string.Join(" ", watch.Skip(3).Take(7).Select(v => v.ToString("0.0"))));

            var ph = Put("phone@body", world, At(spots["phone"]), true, "Telephone"); ph.transform.rotation = Quaternion.Euler(0f, 205f, 6f); game.Phone = ph.transform; var spot = new GameObject("Telephone light").AddComponent<Light>(); spot.transform.SetParent(world, false); spot.transform.position = ph.transform.position + new Vector3(-.75f, .55f, -.65f); spot.type = LightType.Point; spot.color = new Color(1f, .74f, .55f); spot.range = 2.6f; spot.intensity = 1.5f;
            var eye = new GameObject("View").AddComponent<Camera>(); eye.nearClipPlane = .08f; eye.farClipPlane = 140f; eye.fieldOfView = 56f; eye.allowHDR = true; eye.clearFlags = CameraClearFlags.Skybox; eye.gameObject.AddComponent<AudioListener>(); var data = eye.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.None; data.requiresDepthTexture = true; data.dithering = true; game.View = eye; eye.transform.position = start + new Vector3(.4f, 1.7f, -3f);

            // small lights and dust
            Material CardOf(string n, int kind, Color tint, float soft, bool add = true) => Mat(n, "Card", m => { m.SetFloat("_Kind", kind); foreach (var (k, i) in new[] { "_KIND_DOT", "_KIND_BEAM", "_KIND_WATER", "_KIND_LEAF" }.Select((k, i) => (k, i))) if (i == kind) m.EnableKeyword(k); else m.DisableKeyword(k); m.SetColor("_Tint", tint); m.SetFloat("_Soft", soft); m.SetFloat("_To", add ? 1 : 10); });
            ParticleSystem Motes(string n, Material m, Vector3 at, Vector3 box, int count, float size, float life, Vector3 drift, float wander) { var p = new GameObject(n).AddComponent<ParticleSystem>(); p.transform.SetParent(world, false); p.transform.position = at; var main = p.main; main.loop = true; main.prewarm = true; main.startLifetime = life; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size * 1.4f); main.maxParticles = count; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); var e = p.emission; e.rateOverTime = count / life; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = drift.x; v.y = drift.y; v.z = drift.z; var no = p.noise; no.enabled = true; no.strength = wander; no.frequency = .35f; no.scrollSpeed = .2f; var col = p.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(.4f, .5f), new GradientAlphaKey(1f, .75f), new GradientAlphaKey(0f, 1f) }); col.color = g; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = .2f; return p; }
            Motes("Fireflies", CardOf("firefly", 0, Bright("C9F06A", 3.2f), .2f), new Vector3(0f, 1.3f, 1f), new Vector3(14f, 2.6f, 9f), 70, .055f, 7f, Vector3.zero, .55f); Motes("Lights below", CardOf("deeplight", 0, Bright("5BF0D6", 2.6f), .4f), new Vector3(0f, -7f, 17f), new Vector3(17f, 20f, 24f), 260, .16f, 11f, new Vector3(0f, .12f, 0f), .6f); Motes("Dust", CardOf("dust", 0, Bright("BFE6DE", .30f), .3f), new Vector3(0f, 2f, 1f), new Vector3(13f, 5f, 9f), 420, .022f, 9f, new Vector3(.10f, -.03f, .05f), .25f); var fall = Motes("Leaves", CardOf("fallen", 3, Bright("7E8F3C", .35f), .05f, false), new Vector3(-1f, 6f, 2.5f), new Vector3(13f, 1f, 9f), 46, .075f, 13f, new Vector3(.12f, -.55f, .08f), .5f); var spin = fall.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            // beams from the moon, between the walls
            Mesh Sheet(string n, Vector3[] p) { var m = new Mesh { name = n, vertices = p, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, colors = Enumerable.Repeat(Color.white, 4).ToArray(), triangles = new[] { 0, 1, 2, 0, 2, 3 } }; m.RecalculateBounds(); AssetDatabase.AddObjectToAsset(m, _store); return m; }
            GameObject Card(string n, Material m, Vector3[] p) { var o = new GameObject(n); o.transform.SetParent(world, false); o.AddComponent<MeshFilter>().sharedMesh = Sheet(n, p); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return o; }
            var beam = CardOf("beam", 1, Bright("6FD0C8", .05f), 2.5f); var sun = -game.Air.Moon.transform.forward; var rnd = new System.Random(4); for (var i = 0; i < 9; i++) { float R(float l, float h) => l + (h - l) * (float)rnd.NextDouble(); var foot = new Vector3(R(-6.5f, 6.5f), R(-4f, .3f), R(3.5f, 15f)); var side = Vector3.Cross(sun, foot - eye.transform.position).normalized * R(.35f, 1.15f); var top = foot + sun * R(9f, 15f); Card("Beam " + i, beam, new[] { foot - side, foot + side, top + side * .6f, top - side * .6f }); }
            // a thin fall of water on the right wall
            var from = new Vector3(8.6f, 9.5f, 15.5f); var water = CardOf("water", 2, Bright("7FC8C8", .12f), .3f); for (var i = 0; i < 3; i++) { var o = new Vector3(-.35f - .12f * i, 0f, -.25f * i); var x = new Vector3(.25f + .1f * i, 0f, -.55f); Card("Water " + i, water, new[] { from + o - x * 1.5f + Vector3.down * 34f, from + o + x * 1.5f + Vector3.down * 34f, from + o + x, from + o - x }); }
            var sound = new GameObject("Sound").AddComponent<RimSound>(); sound.Ears = eye.transform; var at = new GameObject("Water place").transform; at.SetParent(world, false); at.position = new Vector3(7f, 1f, 14f); sound.Water = at; game.Sound = sound; var hud = new GameObject("Words").AddComponent<RimHud>(); hud.Font = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Fonts/GFSDidot-Regular.ttf"); game.Hud = hud; if (hud.Font == null) throw new Exception("no font"); var bal = At(spots["balcony"]); game.Wood = new Bounds(new Vector3(bal.x + 1.5f, 0f, bal.z + 1.1f), new Vector3(3.2f, 1f, 2.9f)); game.Yaw = 0f;
        }
    }
}
