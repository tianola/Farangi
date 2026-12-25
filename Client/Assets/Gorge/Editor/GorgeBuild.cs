using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    /// <summary>Makes the scene of the gorge from its map. Run Art/Gorge/gorge.ps1; nothing is placed by hand.</summary>
    public static class GorgeBuild
    {
        private const string Folder = "Assets/Gorge/", Made = Folder + "Made/", ScenePath = Folder + "Scene/Gorge.unity"; private static UnityEngine.Object _store; private static long _tris; private static int _pieces;

        public static void Make()
        {
            Directory.CreateDirectory(Made); Directory.CreateDirectory(Folder + "Scene"); AssetDatabase.Refresh(); RimBuild.Mats.Clear(); RimBuild._means = null; var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); AssetDatabase.DeleteAsset(Made + "Meshes.asset"); _store = ScriptableObject.CreateInstance<RimStore>(); AssetDatabase.CreateAsset(_store, Made + "Meshes.asset"); RimBuild._store = _store; _tris = 0; _pieces = 0; UnityEngine.Random.InitState(3); Pile.Dice = new System.Random(3); Surfaces();
            var info = RimBuild.JsonNode.Read(File.ReadAllText(Path.Combine(RimBuild.Raw, "rim.json"))); var place = GorgeMap.Place; var rock = new GorgeRock(place); var timber = new GorgeTimber(place, rock); var world = new GameObject("World").transform; var parts = new List<NamedPart>(); var templates = new List<NamedPart>(); void Part(string id, GameObject o) => parts.Add(new NamedPart { Id = id, What = o });

            var land = Group("Land", world); foreach (var (name, pile) in rock.Build()) Emit(name, pile, land).AddComponent<MeshCollider>();
            // decks, in groups that turn together
            var built = Group("Built", world); foreach (var layer in place.Decks.Where(d => d.Shift == null).GroupBy(d => (d.Layer, d.Z > 25f, Mathf.FloorToInt(d.Y / 12f)))) { var p = new Pile(); foreach (var d in layer) timber.Deck(p, d); if (!p.Empty) Emit("Decks " + layer.Key, p, built); foreach (var d in layer) Hard(d, built); }
            var still = new Pile(); foreach (var c in place.Climbs.Where(c => c.Shift == null)) timber.Climb(still, c); foreach (var c in place.Cars) timber.Cable(still, c); foreach (var h in place.Kind("hoist")) timber.Hoist(still, h); Emit("Ropes and cables", still, built);
            foreach (var s in place.Shifts.Where(s => s.Id != "doors")) for (var v = 0; v < s.Variants; v++) { var root = Group(s.Id + " " + v, built); var p = new Pile(); foreach (var d in place.Decks.Where(d => d.Shift == s.Id && d.Variant == v)) { timber.Deck(p, d); Hard(d, root); } foreach (var c in place.Climbs.Where(c => c.Shift == s.Id && c.Variant == v)) timber.Climb(p, c); if (!p.Empty) Emit("Turning", p, root); root.gameObject.SetActive(v == 0); Part("shift/" + s.Id + "/" + v, root.gameObject); }
            // houses and fronts the map knows
            var n = 0; var homes = new Pile(); var fronts = new Pile(); foreach (var b in place.Blocks) { var far = b.Z > 25f; var at = new Vector3(b.X, b.Y, b.Z); if (b.Look == "house") timber.House(homes, at, far ? 180f : 0f, b.HalfX * 2f, b.HalfZ * 2f, 2.75f, 4f, true, true, n++ % 4, b.Y == -16f); else if (b.Look == "facade") timber.Front(fronts, at, far ? 180f : 0f, 3.4f, 5f, true); if (b.Look != "well") Box(built, at + Vector3.up * b.Tall * .5f, Quaternion.Euler(0f, b.Yaw, 0f), new Vector3(Mathf.Max(.2f, b.HalfX * 2f), b.Tall, Mathf.Max(.2f, (b.HalfZ > 0f ? b.HalfZ : b.HalfX) * 2f))); } Emit("Homes", homes, built); Emit("Fronts", fronts, built);
            var fill = Group("Hanging town", world); foreach (var (name, pile) in timber.Fill()) Emit(name, pile, fill); var green = new GameObject("Plants and rocks").AddComponent<GorgeGreen>(); green.transform.SetParent(world, false); new GorgeField(place, rock, timber).Fill(green, _store, Made);
            var farm = new Pile(); GorgeThings.FarmHouse(farm, timber); Emit("Farm house", farm, built); foreach (var s in new[] { -1f, 1f }) Box(built, new Vector3(13f, 4.2f, -18f + s * 2.2f), Quaternion.Euler(s * 29f, 0f, 0f), new Vector3(10.8f, .2f, 5.1f)); Box(built, new Vector3(4.7f, -.06f, 1.35f), Quaternion.identity, new Vector3(1.6f, .14f, 2.4f)); var yard = new Pile(); GorgeThings.Farm(yard, timber); Emit("Yard", yard, built); var town = new Pile(); GorgeThings.Town(town, place, timber); Emit("Stalls", town, built);
            foreach (var s in place.Kind("soil")) foreach (var wet in new[] { false, true }) { var p = new Pile(); GorgeThings.Bed(p, wet ? "earth#wet" : "earth", wet ? .012f : 0f); var o = Emit(s.Id, p, built, false); o.transform.position = GorgeRock.V(s.At); if (wet) { o.SetActive(false); Part("wet/" + s.Id, o); } }

            // what moves
            var moving = Group("Moving", world); foreach (var c in place.Cars) { var o = Emit("Car", GorgeTimber.Cabin(), moving); o.transform.position = GorgeRock.V(c.Stops[0]); Light(o.transform, new Vector3(.4f, 1.8f, 0f), 6f, 2.4f, new Color(1f, .66f, .34f)); Part("car/" + c.Id, o); } foreach (var h in place.Kind("hoist")) { var o = Emit("Basket", GorgeTimber.Basket(), moving); o.transform.position = GorgeRock.V(h.At); Part("hoist/" + h.Id, o); }
            var who = 0; foreach (var d in place.People) { var o = RimBuild.Put("paper@" + who++ % 7, moving, GorgeRock.V(d.Places[0]), true, "Paper " + d.Id); Part("person/" + d.Id, o); }
            var crowd = new GameObject("Townspeople").AddComponent<GorgeCrowd>(); crowd.transform.SetParent(world, false); crowd.Walkers = Walkers(place, crowd.transform); Debug.Log($"[Gorge] {crowd.Walkers.Length} people walk about");
            foreach (var s in place.Kind("phone")) { var o = RimBuild.Put("phone@body", moving, GorgeRock.V(s.At) + new Vector3(0f, 1.2f, .1f), true, "Telephone"); o.transform.localScale = Vector3.one * 1.15f; o.transform.rotation = Quaternion.Euler(0f, 205f, 6f); Part("phone/" + s.Id, o); }
            // shapes that are copied while playing
            var forms = Group("Forms", world); void Form(string id, GameObject o) { templates.Add(new NamedPart { Id = id, What = o }); o.SetActive(false); } foreach (var c in GorgeItems.Crops) for (var k = 0; k < 3; k++) Form($"crop/{c.Id}/{k}", Emit(c.Id + k, GorgeThings.Crop(c.Id, k), forms)); foreach (var i in GorgeItems.All.Where(i => i.Kind == "find")) { var o = Emit(i.Id, GorgeThings.Find(i.Id), forms); o.transform.localScale = Vector3.one * 1.35f; Light(o.transform, new Vector3(0f, .5f, 0f), 2.2f, .9f, new Color(.62f, 1f, .90f)); Form("find/" + i.Id, o); }
            var hero = RimBuild.Hero(info); hero.transform.SetParent(forms, false); hero.gameObject.AddComponent<GorgeActor>().Courier = hero; Form("player", hero.gameObject);

            // light, air, eye, sound
            var game = new GameObject("Gorge"); var air = game.AddComponent<RimAir>(); var look = game.AddComponent<GorgeLook>(); var moon = new GameObject("Moonlight").AddComponent<Light>(); moon.type = LightType.Directional; moon.shadows = LightShadows.Soft; moon.shadowBias = .6f; moon.shadowNormalBias = .5f; var sky = new Vector3(-.34f, .60f, .72f).normalized; moon.transform.rotation = Quaternion.LookRotation(-sky); air.Moon = moon; var face = new Pile(); face.Pane("moon", Vector3.zero, Quaternion.identity, 26f, 26f, 1f); var disc = Emit("Moon", face, world, false); disc.transform.position = sky * 235f; disc.transform.rotation = Quaternion.LookRotation(-sky);
            var lamps = Group("Lamps", world); air.Lamps = timber.Lamps.Select(l => Light(lamps, l.at, l.reach, l.power, l.colour)).ToArray(); air.LampAir = .0022f; air.Shape = new Vector4(.006f, .012f, -3f, .075f); (look.Moods, look.Day, look.Dusk) = Moods();
            var random = new System.Random(11); var noise = new byte[32 * 32 * 32]; random.NextBytes(noise); var lattice = new Texture3D(32, 32, 32, TextureFormat.R8, false) { name = "Lattice", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; lattice.SetPixelData(noise, 0); lattice.Apply(false, false); AssetDatabase.AddObjectToAsset(lattice, _store); air.Lattice = lattice;
            RenderSettings.skybox = RimBuild.Mat("sky", "Sky"); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; var grade = new GameObject("Grade").AddComponent<Volume>(); grade.isGlobal = true; grade.sharedProfile = RimBuild.Grade(); look.Grade = grade;
            var eye = new GameObject("View").AddComponent<Camera>(); eye.nearClipPlane = .08f; eye.farClipPlane = 280f; eye.fieldOfView = 58f; eye.allowHDR = true; eye.clearFlags = CameraClearFlags.Skybox; eye.gameObject.AddComponent<AudioListener>(); var data = eye.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.None; data.requiresDepthTexture = true; data.dithering = true; look.View = eye; look.Crowd = crowd; crowd.Eye = eye.transform; green.Eye = eye; look.Air = air; air.Near = eye.transform; Dust(eye.transform);
            var sound = new GameObject("Sound").AddComponent<RimSound>(); sound.Ears = eye.transform; look.Sound = sound; look.Parts = parts.ToArray(); look.Templates = templates.ToArray(); look.Settle(-10f, 0f);
            var client = game.AddComponent<GorgeClient>(); var hud = new GameObject("Words").AddComponent<GorgeHud>(); hud.Font = AssetDatabase.LoadAssetAtPath<Font>(RimBuild.Folder + "Fonts/GFSDidot-Regular.ttf"); if (hud.Font == null) throw new Exception("no font"); client.Hud = hud; client.Look = look; client.Font = hud.Font;
            EditorUtility.SetDirty(_store); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene, ScenePath); Debug.Log($"[Gorge] scene, {_tris / 1000} thousand triangles in {_pieces} pieces, {air.Lamps.Length} lamps"); if (RimBuild.Arg("-gorgeShots") != null) Shots();
        }

        // One to three people for every wide floor of the town and of the fronts, on lines that cross nothing.
        private static Walker[] Walkers(GorgePlace place, Transform under)
        {
            var dice = new System.Random(41); float R(float a, float b) => a + (b - a) * (float)dice.NextDouble(); var all = new List<Walker>(); foreach (var d in place.Decks)
            {
                if (d.Y > -5f || d.Y < -60f || d.Slope != 0f || d.Shift != null || d.HalfX < 1.2f || d.HalfZ < 1.2f || d.HalfX * d.HalfZ < 6f) continue; var many = Mathf.Clamp((int)(d.HalfX * d.HalfZ / 7f), 1, 4); for (int k = 0, tries = 0; k < many && tries < 60; tries++)
                {
                    P3 a = d.World(R(-d.HalfX + .7f, d.HalfX - .7f), R(-d.HalfZ + .7f, d.HalfZ - .7f)), b = d.World(R(-d.HalfX + .7f, d.HalfX - .7f), R(-d.HalfZ + .7f, d.HalfZ - .7f)); Vector3 from = GorgeRock.V(a), to = GorgeRock.V(b); if ((to - from).magnitude < 2.2f) continue; var ok = true;
                    for (var i = 0; i <= 24 && ok; i++) { var q = Vector3.Lerp(from, to, i / 24f); foreach (var s in place.Spots) if (Mathf.Abs(s.At.y - q.y) < 2f && new Vector2(s.At.x - q.x, s.At.z - q.z).sqrMagnitude < .9f) ok = false; foreach (var w in place.Blocks) if (w.Y < q.y + 1.5f && w.Y + w.Tall > q.y + .1f) { var l = Quaternion.Euler(0f, -w.Yaw, 0f) * new Vector3(q.x - w.X, 0f, q.z - w.Z); if (Mathf.Abs(l.x) < w.HalfX + .45f && Mathf.Abs(l.z) < Mathf.Max(w.HalfZ, w.HalfX * (w.HalfZ == 0f ? 1f : 0f)) + .45f) ok = false; } foreach (var c in place.Climbs) if (Mathf.Abs(c.Foot.y - q.y) < 1f && new Vector2(c.Foot.x - q.x, c.Foot.z - q.z).sqrMagnitude < 1f || Mathf.Abs(c.Head.y - q.y) < 1f && new Vector2(c.Head.x - q.x, c.Head.z - q.z).sqrMagnitude < 1f) ok = false; }
                    if (!ok) continue; var o = RimBuild.Put("paper@" + dice.Next(7), under, from, true, "Somebody " + all.Count); o.transform.localScale = Vector3.one * R(.86f, 1.06f); all.Add(new Walker { Body = o.transform, From = from, To = to, Pace = R(.55f, 1.05f), Rest = R(3f, 12f), Phase = R(0f, 60f), Late = d.Y < -40f || k == many - 1 && many > 1 }); k++;
                }
            }
            return all.ToArray();
        }

        private static Transform Group(string name, Transform under) { var t = new GameObject(name).transform; t.SetParent(under, false); return t; }
        private static GameObject Emit(string name, Pile pile, Transform under, bool shadow = true)
        {
            var (mesh, mats, tris) = pile.Mesh(name); AssetDatabase.AddObjectToAsset(mesh, _store); _tris += tris; _pieces += mats.Length; var o = new GameObject(name); o.transform.SetParent(under, false); o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.Select(RimBuild.M).ToArray(); r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; return o;
        }
        private static void Box(Transform under, Vector3 at, Quaternion turn, Vector3 size) { var o = new GameObject("Hard"); o.transform.SetParent(under, false); o.transform.SetPositionAndRotation(at, turn); o.AddComponent<BoxCollider>().size = size; }
        private static void Hard(Deck d, Transform under) { if (d.Look != "earth" && d.Look != "moss") Box(under, new Vector3(d.X, d.Y - .1f, d.Z), Quaternion.Euler(0f, d.Yaw, 0f) * Quaternion.Euler(-Mathf.Atan(d.Slope) * Mathf.Rad2Deg, 0f, 0f), new Vector3(d.HalfX * 2f, .16f, d.HalfZ * 2f * Mathf.Sqrt(1f + d.Slope * d.Slope))); }
        private static Light Light(Transform under, Vector3 at, float reach, float power, Color colour) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(under, false); l.transform.localPosition = at; l.type = LightType.Point; l.range = reach; l.intensity = power; l.color = colour; l.shadows = LightShadows.None; return l; }

        private static void Surfaces()
        {
            void Solid(string name, string map, string light, string dark, string edge, float scale, bool uv, float moss = 0f, float paint = .3f, float relief = 1f, float spec = .04f, float gloss = 20f, bool two = false) => RimBuild.Mats[name] = RimBuild.Solid(name, map, light, dark, edge, scale, uv, moss, paint, relief, spec, gloss, two: two);
            Solid("soil", "rock_face_03", "4A3B2D", "17110D", "655440", .9f, false, 1f, .15f, .8f); Solid("earth", "rock_face_03", "6A4C34", "20140D", "8C6A4A", 1.6f, false, 0f, .15f, 1.1f); Solid("earth#wet", "rock_face_03", "33241A", "0D0806", "4A3628", 1.6f, false, 0f, .15f, 1.1f, .35f, 40f);
            Solid("stage", "old_planks_02", "6E6259", "1B1719", "9C8E7C", 1f, true, .15f, .15f, .8f, .12f, 30f); Solid("front#a", "card", "8E9A92", "2C3636", "C6CDBE", 1f, true, .1f, .3f, .8f); Solid("front#b", "card", "A48F78", "3A2C26", "D2BE9E", 1f, true, .1f, .3f, .8f); Solid("front#c", "card", "76728E", "25223A", "AAA4C0", 1f, true, .1f, .3f, .8f); Solid("front#roof", "card", "56464C", "1C1519", "8A747A", 1f, true, .2f, .3f, 1f); Solid("front#dark", "card", "191A22", "08080C", "2A2C36", 1f, true, two: true); Solid("front#door", "card", "4E6E6A", "16201F", "8DA79E", 1f, true, 0f, .3f, .8f);
            Solid("sack", "cloth", "9A8462", "33281B", "C2AC86", 5f, false, 0f, .1f, 1f, two: true); Solid("cloth#a", "cloth", "C9BEA2", "5A5040", "E2D8BC", 5f, false, 0f, .1f, .8f, two: true); Solid("cloth#b", "cloth", "5C7A78", "1B2A2C", "8FA9A2", 5f, false, 0f, .1f, .8f, two: true); Solid("clay", "leather", "B07A56", "3C2216", "D6A47C", 4f, false, 0f, .1f, .5f, .15f, 24f); Solid("glass", "leather", "8FB6B0", "1E3436", "D8F2EA", 4f, false, 0f, .1f, .1f, 1.2f, 70f);
            Solid("onion", "leather", "C79A58", "55341A", "EBCB8E", 5f, false, 0f, .1f, .4f, .35f, 30f); Solid("tomato", "leather", "BE5A2C", "4C1A0C", "E89058", 4f, false, 0f, .05f, .2f, .6f, 44f); Solid("pumpkin", "leather", "C47A2E", "4A240E", "EAAE64", 3f, false, 0f, .1f, .4f, .25f, 26f);
            RimBuild.Mats["soil"].SetColor("_Moss", RimBuild.Hex("3C4A26")); RimBuild.Mats["soil"].SetColor("_MossDark", RimBuild.Hex("0C1610"));
            RimBuild.Mats["petal#white"] = RimBuild.Leaf("petal#white", "E8E2CC", "8E9A84", "F2EFE2", 1.1f, .1f, 0f, .05f); RimBuild.Mats["petal#violet"] = RimBuild.Leaf("petal#violet", "8E78C8", "3A2C66", "6E8AC4", 1.1f, .1f, 0f, .05f); RimBuild.Mats["petal#yellow"] = RimBuild.Leaf("petal#yellow", "D8B24A", "7A5A1C", "C98A3A", 1.1f, .1f, 0f, .05f); RimBuild.Mats["straw"] = RimBuild.Leaf("straw", "C2A766", "5A4A26", "A89A5C", 1f, .1f, 0f, .05f); RimBuild.Mats["willow"] = RimBuild.Leaf("willow", "7E9A5A", "10261F", "4E7E6C", 1.1f, .3f, .06f);
            RimBuild.Mats["bulb"] = RimBuild.Mat("bulb", "Glow", m => { m.SetColor("_Core", RimBuild.Bright("FFC27A", 5f)); m.SetColor("_Rim", RimBuild.Bright("F08A34", 2.4f)); m.SetColor("_Second", Color.black); m.SetFloat("_Kinds", 0f); m.SetFloat("_Pane", 0f); m.SetFloat("_Flicker", .12f); });
        }

        // Warm and moonlit at the farm, green and lamplit in the town, violet and dusty among the fronts.
        private static (GorgeMood[], GorgeMood, GorgeMood) Moods()
        {
            GorgeMood M(float height, string sky, float s, string side, float si, string deep, float d, string back, float b, string airMoon, float am, string airSky, float as_, string airDeep, float ad, string violet, float v, float thick, float below, string moon, float power) => new GorgeMood { Height = height, Sky = RimBuild.Bright(sky, s), Side = RimBuild.Bright(side, si), Deep = RimBuild.Bright(deep, d), Back = RimBuild.Bright(back, b), AirMoon = RimBuild.Bright(airMoon, am), AirSky = RimBuild.Bright(airSky, as_), AirDeep = RimBuild.Bright(airDeep, ad), AirViolet = RimBuild.Bright(violet, v), Thick = thick, ThickBelow = below, Moon = RimBuild.Hex(moon), MoonPower = power };
            var day = M(0f, "7FA8A2", 1.15f, "5A7C7A", .9f, "3A4A54", .8f, "D8F0DC", .5f, "C2DCC4", .22f, "4A7676", .36f, "1E4C54", .34f, "3A4680", .18f, .0042f, .009f, "FFF0D2", 1.0f); var dusk = M(0f, "8A6068", .9f, "5C4250", .75f, "2E2648", .7f, "FFC890", .5f, "F09A62", .26f, "4E3444", .36f, "1C2A48", .34f, "4A2A78", .30f, .0050f, .010f, "FFB47A", .92f);
            return (new[] { M(1f, "3A7078", .62f, "24464E", .5f, "2A2C48", .5f, "8CE6D4", .5f, "6FC8B8", .22f, "14454C", .34f, "083C46", .30f, "2C2A72", .26f, .0040f, .009f, "B4E4D6", .74f), M(-16f, "2C6470", .70f, "1C424E", .58f, "24304E", .65f, "7FE6DC", .55f, "5FC4BC", .20f, "0F3F4A", .32f, "063A46", .32f, "302C80", .28f, .0055f, .011f, "9ADFDA", 1.0f), M(-46f, "5A5868", .85f, "3C3A4C", .8f, "3E3040", .8f, "D8CCE0", .5f, "9A948E", .17f, "2E2D38", .30f, "221F2C", .30f, "4A2C50", .20f, .0036f, .008f, "CFC8D8", .85f), M(-76f, "46424E", .85f, "34303E", .75f, "44303C", .85f, "C4B4D0", .45f, "7C7680", .15f, "24222E", .30f, "1C1824", .32f, "552840", .20f, .0058f, .010f, "B4A8C4", .62f) }, day, dusk);
        }

        private static void Dust(Transform eye)
        {
            void Motes(string name, Color tint, float soft, Vector3 box, int count, float size, float life, Vector3 drift, float wander)
            {
                var card = RimBuild.Mat("gorge " + name, "Card", m => { m.SetFloat("_Kind", 0); m.EnableKeyword("_KIND_DOT"); m.SetColor("_Tint", tint); m.SetFloat("_Soft", soft); m.SetFloat("_To", 1); }); var p = new GameObject(name).AddComponent<ParticleSystem>(); p.transform.SetParent(eye, false); p.transform.localPosition = new Vector3(0f, 0f, box.z * .4f); var main = p.main; main.loop = true; main.prewarm = true; main.startLifetime = life; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size * 1.4f); main.maxParticles = count; main.simulationSpace = ParticleSystemSimulationSpace.World; var e = p.emission; e.rateOverTime = count / life; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
                var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = drift.x; v.y = drift.y; v.z = drift.z; var n = p.noise; n.enabled = true; n.strength = wander; n.frequency = .35f; n.scrollSpeed = .2f; var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .25f), new GradientAlphaKey(.4f, .5f), new GradientAlphaKey(1f, .75f), new GradientAlphaKey(0f, 1f) }); c.color = g; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = card; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = .2f;
            }
            Motes("Fireflies", RimBuild.Bright("C9F06A", 2.6f), .2f, new Vector3(26f, 7f, 22f), 70, .05f, 7f, Vector3.zero, .5f); Motes("Dust", RimBuild.Bright("BFE6DE", .28f), .3f, new Vector3(12f, 7f, 11f), 320, .02f, 8f, new Vector3(.1f, -.03f, .05f), .25f); Motes("Far lights", RimBuild.Bright("5BF0D6", 2.2f), .4f, new Vector3(50f, 34f, 46f), 170, .15f, 11f, new Vector3(0f, .12f, 0f), .6f);
        }

        // ---- pictures and the program ----

        public static void Shots()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath); var folder = RimBuild.Arg("-gorgeShots"); Directory.CreateDirectory(folder); var before = RimBuild.Swap();
            try
            {
                var look = UnityEngine.Object.FindAnyObjectByType<GorgeLook>(); var cam = look.View; cam.enabled = false; var green = UnityEngine.Object.FindAnyObjectByType<GorgeGreen>(); Shader.SetGlobalFloat("_RimGrey", 0f); foreach (var l in look.Air.Lamps) l.enabled = true; void Shot(string name, Vector3 eye, Vector3 at, float fov, float hour)
                {
                    look.Settle(eye.y, hour * 60f); look.Air.Push(.5f); var sorted = look.Air.Lamps.OrderBy(l => (l.transform.position - eye).sqrMagnitude).ToArray(); for (var i = 0; i < sorted.Length; i++) sorted[i].enabled = (sorted[i].transform.position - eye).magnitude < 60f; look.Air.Lamps = sorted; look.Air.Push(0f); var o = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var twin = UnityEngine.Object.Instantiate(cam.gameObject).GetComponent<Camera>(); twin.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye)); twin.fieldOfView = fov; twin.aspect = 16f / 9f; green.Draw(twin); if (name.StartsWith("0") || name.StartsWith("1")) Debug.Log($"[Gorge] {name}: {green.Drawn} copies, {green.Triangles / 1000} thousand triangles"); for (var i = 0; i < 3; i++) { green.Draw(twin); RenderPipeline.SubmitRenderRequest(twin, new RenderPipeline.StandardRequest { destination = o }); } RenderTexture.active = o; var p = new Texture2D(1600, 900, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); p.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), p.EncodeToPNG()); RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(p); UnityEngine.Object.DestroyImmediate(twin.gameObject); o.Release();
                }
                var only = RimBuild.Arg("-gorgeOnly"); void Take(string name, Vector3 eye, Vector3 at, float fov = 58f, float hour = 0f) { if (only == null || only.Split(',').Any(name.StartsWith)) Shot(name, eye, at, fov, hour); }
                Take("01-door", new Vector3(13f, 1.7f, -12f), new Vector3(1f, .8f, 0f)); Take("02-beds", new Vector3(-6.5f, 2.2f, -10.4f), new Vector3(-13f, .2f, -16f)); Take("03-house", new Vector3(4f, 1.7f, -7.5f), new Vector3(13.5f, 2f, -16f)); Take("04-inside", new Vector3(12.8f, 1.7f, -14.6f), new Vector3(13f, 1f, -21f), 72f); Take("05-rim", new Vector3(.8f, 1.7f, -2.2f), new Vector3(1.5f, .4f, 14f)); Take("06-over", new Vector3(1f, 2.2f, 2.4f), new Vector3(-6f, -18f, 20f)); Take("07-stairs", new Vector3(5.2f, 1.6f, 1.5f), new Vector3(14f, -5f, 2.6f)); Take("08-square", new Vector3(-6.8f, -14.2f, 9.6f), new Vector3(-17f, -15.4f, 2f)); Take("09-bridge", new Vector3(-12f, -14.4f, 9f), new Vector3(-10f, -11f, 40f)); Take("10-back", new Vector3(-8f, -10.2f, 41f), new Vector3(-6f, -13f, 2f)); Take("11-lane", new Vector3(20f, -23.4f, 24f), new Vector3(10f, -26f, 2f)); Take("12-pier", new Vector3(-5f, -32.3f, 6.6f), new Vector3(-13f, -33.4f, 5f)); Take("13-fronts", new Vector3(9f, -42.3f, 8.4f), new Vector3(-4f, -43.2f, 2f)); Take("14-behind", new Vector3(3f, -45f, 26f), new Vector3(-2f, -52f, 2f)); Take("15-low", new Vector3(-21f, -74.3f, 9.6f), new Vector3(-31f, -73f, 3f)); Take("16-whole", new Vector3(34f, -8f, 23f), new Vector3(-20f, -20f, 22f), 66f); Take("17-far", new Vector3(0f, 3f, 2f), new Vector3(3f, 2f, 45f), 66f); foreach (var h in new[] { 6.5f, 12f, 18.5f }) { Take($"20-door-{h:00}", new Vector3(13f, 1.7f, -12f), new Vector3(1f, .8f, 0f), 58f, h); Take($"21-back-{h:00}", new Vector3(-8f, -10.2f, 41f), new Vector3(-6f, -13f, 2f), 58f, h); Take($"22-square-{h:00}", new Vector3(-6.8f, -14.2f, 9.6f), new Vector3(-17f, -15.4f, 2f), 58f, h); }
            }
            finally { RimBuild.Restore(before); }
        }

        public static void Windows()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Artifacts/Farangi/Farangi.exe")); Directory.CreateDirectory(Path.GetDirectoryName(output)); var before = RimBuild.Swap(); var product = PlayerSettings.productName; var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone); var mode = PlayerSettings.fullScreenMode; var idle = PlayerSettings.runInBackground;
            try { PlayerSettings.productName = "Farangi"; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true; var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneWindows64 }); if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Gorge: " + report.summary.result); Debug.Log("[Gorge] built " + output + ", " + report.summary.totalSize / 1048576 + " MB"); }
            finally { PlayerSettings.productName = product; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend); PlayerSettings.fullScreenMode = mode; PlayerSettings.runInBackground = idle; RimBuild.Restore(before); }
        }
    }
}
