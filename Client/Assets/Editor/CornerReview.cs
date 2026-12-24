using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.EditorBuild
{
    // Photographs the first realistic corner in four lights for the owner to compare with the target
    // picture. Nothing here reaches the game: its models wait in Assets/Corner, outside git.
    public static partial class CornerReview
    {
        private const string Root = "Assets/Corner/";
        private const int Width = 1920, Height = 1080;

        private sealed class Hour
        {
            public string Name, Sky; public float SkyLight, SkyLongitude, SunFrom, FarmSun, SunHeight, Sun, Fog, Haze = 1f, Exposure, Warmth; public Color SunColour; public bool Lamps;
        }

        // SunFrom is the direction the light comes from, in degrees from +x towards +z. The sea is at -z.
        private static readonly Hour[] Hours =
        {
            new Hour { Name = "0900", Sky = "kloofendal_misty_morning_puresky_2k", SkyLight = 1.0f, SkyLongitude = -42.8f, SunFrom = 38f, FarmSun = 38f, SunHeight = 27f, Sun = 3.4f, SunColour = new Color(1f, .86f, .68f), Fog = .0042f, Exposure = .1f, Warmth = 6f },
            new Hour { Name = "1300", Sky = "qwantani_noon_puresky_2k", SkyLight = 1.35f, SkyLongitude = -36f, SunFrom = -28f, FarmSun = 58f, SunHeight = 60f, Sun = 4.6f, SunColour = new Color(1f, .955f, .89f), Fog = .0016f, Exposure = .15f, Warmth = 0f },
            new Hour { Name = "1830", Sky = "belfast_sunset_puresky_2k", SkyLight = .46f, SkyLongitude = -37.4f, SunFrom = -73f, FarmSun = 33f, SunHeight = 24f, Sun = 5.2f, SunColour = new Color(1f, .66f, .36f), Fog = .0045f, Haze = .38f, Exposure = .3f, Warmth = 16f },
            new Hour { Name = "2200", Sky = "rogland_clear_night_2k", SkyLight = .22f, SkyLongitude = 10.4f, SunFrom = -120f, FarmSun = 60f, SunHeight = 42f, Sun = .5f, SunColour = new Color(.60f, .72f, 1f), Fog = .003f, Haze = .28f, Exposure = 1.0f, Warmth = -4f, Lamps = true }
        };

        private static readonly Dictionary<string, Color> Tints = new Dictionary<string, Color>
        {
            ["pale"] = new Color(1.12f, 1.12f, 1.2f), ["ochre"] = new Color(1.25f, 1.1f, .85f), ["warm"] = new Color(1f, .94f, .84f),
            ["stone"] = new Color(.80f, .76f, .70f), ["kerb"] = new Color(.60f, .59f, .57f), ["brown"] = new Color(.62f, .48f, .42f),
            ["green"] = new Color(.38f, .50f, .40f), ["blue"] = new Color(.42f, .54f, .66f), ["dark"] = new Color(.42f, .36f, .33f),
            ["grey"] = new Color(.62f, .62f, .60f), ["sand"] = new Color(1.25f, 1.02f, .66f), ["rust"] = new Color(1.0f, .52f, .34f),
            ["crate"] = new Color(.95f, .86f, .72f), ["shirt"] = new Color(.62f, .62f, .66f)
        };

        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly List<Material> glowing = new List<Material>();
        private static readonly List<GameObject> lamps = new List<GameObject>();
        private static Transform street, farm;

        public static void Shoot()
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-cornerShots");
            var folder = at >= 0 ? args[at + 1] : "../Artifacts/corner";
            var only = Array.IndexOf(args, "-cornerOnly") is var o && o >= 0 ? args[o + 1] : string.Empty;
            Directory.CreateDirectory(folder);
            Import();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var pipeline = UnityEngine.Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline);
            var phone = Array.IndexOf(args, "-cornerPhone") >= 0; var limit = QualitySettings.globalTextureMipmapLimit;
            if (phone)
            {
                pipeline = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset"));
                QualitySettings.globalTextureMipmapLimit = 1;
            }
            else
            {
                pipeline.shadowDistance = 70f; pipeline.shadowCascadeCount = 4; pipeline.mainLightShadowmapResolution = 4096;
                pipeline.msaaSampleCount = 4; pipeline.maxAdditionalLightsCount = 8;
            }
            var before = QualitySettings.renderPipeline; var sharpness = QualitySettings.anisotropicFiltering; var smoothing = QualitySettings.antiAliasing;
            QualitySettings.renderPipeline = pipeline;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            var looks = Array.IndexOf(args, "-cornerLooks") is var l && l >= 0 ? args[l + 1].Split(' ') : null;
            if (looks != null) Mirror(pipeline);
            try
            {
                Build(looks == null ? null : Looks()[0]);
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowBias = .02f; sun.shadowNormalBias = .25f;
                RenderSettings.sun = sun;
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.allowHDR = true; camera.nearClipPlane = .05f; camera.farClipPlane = 900f;
                var extra = camera.GetUniversalAdditionalCameraData();
                extra.renderPostProcessing = true; extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; extra.antialiasingQuality = AntialiasingQuality.High;
                var profile = Grade(out var colour, out var white);
                var target = new RenderTexture(Width, Height, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                void Take(Hour hour, (string name, bool farm, Vector3 from, Vector3 at, float field, Vector3 probe, float eye, Action dress) shot, string file)
                {
                    from = shot.farm ? hour.FarmSun : hour.SunFrom; Light(hour, sun, colour, white);
                    street.gameObject.SetActive(!shot.farm); farm.gameObject.SetActive(shot.farm);
                    shot.dress?.Invoke(); colour.postExposure.Override(hour.Exposure + shot.eye + (shot.farm && look != null ? look.FarmEye : 0f));
                    camera.transform.SetPositionAndRotation(shot.from, Quaternion.LookRotation(shot.at - shot.from));
                    camera.fieldOfView = shot.field; RenderSettings.fogColor = Haze(hour, shot.at - shot.from).gamma;
                    Reflect(shot.probe, hour, folder);
                    for (var i = 0; i < 2; i++)
                        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                    Save(target, Path.Combine(folder, file + (phone ? "-phone" : string.Empty) + ".jpg"));
                }
                if (looks != null)
                    foreach (var next in Looks())
                    {
                        if (!looks.Contains(next.Name) && !looks.Contains("all")) continue;
                        Build(next); var grade = next.Volume();
                        foreach (var shot in Shots())
                            if (only.Length > 0 ? only.Contains(shot.name) : shot.name != "farm-hands") Take(next.Hour, shot, "look-" + next.Name + "-" + shot.name);
                        UnityEngine.Object.DestroyImmediate(grade);
                    }
                else
                    foreach (var hour in Hours)
                    {
                        if (only.Length > 0 && !only.Contains(hour.Name)) continue;
                        foreach (var shot in Shots())
                            if (only.Length <= 4 || only.Contains(shot.name)) Take(hour, shot, shot.name + "-" + hour.Name);
                    }
            }
            finally { QualitySettings.renderPipeline = before; QualitySettings.globalTextureMipmapLimit = limit; QualitySettings.anisotropicFiltering = sharpness; QualitySettings.antiAliasing = smoothing; }
            Debug.Log("[Corner] done");
        }

        // Blender metres (x right, y back, z up, front at -y) to Unity.
        private static Vector3 At(float x, float y, float z = 0f) => new Vector3(-x, z, -y);

        private static Vector3 Down(float x, float y, float z) => At(x, y, z - .05f * Mathf.Max(0f, y - 8f));

        private static Transform wheelHands, crateHands, car, crate;

        private static IEnumerable<(string name, bool farm, Vector3 from, Vector3 at, float field, Vector3 probe, float eye, Action dress)> Shots()
        {
            var seat = car.TransformPoint(new Vector3(-.32f, 1.36f, .06f));
            yield return ("street-behind", false, At(-1.2f, -9.4f, 2.0f), At(-1.35f, 6f, 1.5f), 50f, At(0f, -3f, 2.2f), 0f, () => Hands(false, false));
            yield return ("street-corner", false, At(5.0f, -4.6f, 1.62f), At(-4.6f, 8.5f, 2.6f), 60f, At(3f, -3f, 2f), 0f, () => Hands(false, false));
            yield return ("street-wheel", false, seat, seat + car.forward * 4f - car.up * .62f, 58f, seat + car.forward * .1f, .75f, () => Hands(true, false));
            yield return ("farm-front", true, Farm(-3.2f, -13.6f, 1.75f), Farm(.9f, 0f, 1.65f), 50f, Farm(0f, -8f, 2f), 0f, () => Hands(false, false));
            yield return ("farm-hands", true, Farm(-1.1f, -9.2f, 1.62f), Farm(.2f, 0f, -1.5f), 60f, Farm(-1.1f, -8.5f, 1.7f), 0f, () => Hands(false, true));
        }

        private static Vector3 Farm(float x, float y, float z) => At(x, y, z);

        private static void Hands(bool wheel, bool holding)
        {
            wheelHands.gameObject.SetActive(wheel);
            crateHands.gameObject.SetActive(holding);
            crate.gameObject.SetActive(holding);
        }

        private static void Build(Look next)
        {
            foreach (var old in new[] { street, farm }) if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            materials.Clear(); glowing.Clear(); lamps.Clear(); look = next;
            BuildStreet(); BuildFarm(); look?.Add?.Invoke();
        }

        private static void BuildStreet()
        {
            street = new GameObject("Street").transform;
            Put("street", street, Vector3.zero, 0f);
            car = Put("pickup", street, At(-1.75f, -3.6f, .03f), 180f);
            Undress(car);
            wheelHands = Put("hands_wheel", car, Vector3.zero, 0f);
            foreach (var side in new[] { -.62f, .62f })
            {
                Lamp(car, car.TransformPoint(new Vector3(side, .72f, 2.35f)), 38f, 260f);
                var beam = lamps[lamps.Count - 1]; beam.GetComponent<Light>().type = LightType.Spot; beam.GetComponent<Light>().spotAngle = 74f; beam.GetComponent<Light>().innerSpotAngle = 24f;
                beam.GetComponent<Light>().color = new Color(1f, .88f, .70f); beam.transform.localRotation = Quaternion.Euler(5f, side * 6f, 0f);
            }
            Lamp(car, car.TransformPoint(new Vector3(-.32f, 1.30f, .42f)), .9f, .16f);
            // the load: three stacks of crates behind the cab, as in the target picture
            for (var i = 0; i < 12; i++)
            {
                var load = Put("crate_tomatoes", car, new Vector3(-.36f + i % 2 * .7f, .80f + i / 4 * .255f, -1.05f - i / 2 % 2 * .42f), i * 3 - 7);
                load.localScale = Vector3.one * 1.15f;
            }
            foreach (var spot in new[] { (4.75f, 1.5f, 180f), (-4.75f, 12.5f, 0f), (4.75f, 26f, 180f), (-4.75f, 40f, 0f) })
            {
                var lamp = Put("street_lamp_01", street, Down(spot.Item1, spot.Item2, .13f), spot.Item3); lamp.localScale = Vector3.one * 1.15f;
                Lamp(street, Down(spot.Item1, spot.Item2, 4.1f), 17f, 34f);
            }
            foreach (var spot in new[] { (6.15f, 5.2f, 1.25f), (6.2f, -1.2f, 1.1f), (-6.1f, 7.2f, 1.3f), (-6.2f, 2.4f, 1.1f), (6.1f, 13.6f, 1.3f) })
                Put("potted_plant_02", street, Down(spot.Item1, spot.Item2, .14f), spot.Item2 * 57f).localScale = Vector3.one * spot.Item3;
            Put("outdoor_table_chair_set_01", street, Down(-5.4f, 9.6f, .14f), 20f); Put("outdoor_table_chair_set_01", street, Down(-5.5f, 11.6f, .14f), 95f);
            Put("covered_car", street, Down(3.15f, 16.5f, .05f), 180f);
            Put("island_tree_02", street, Down(8.2f, 20.2f, 0f), 40f).localScale = Vector3.one * 1.35f;
            Put("wine_barrel_01", street, At(-6.1f, 4.4f, .14f), 0f);
            for (var i = 0; i < 4; i++) Put("crate_tomatoes", street, At(-5.9f + i % 2 * .08f, 5.5f + i / 2 * .5f, .27f + i % 2 * .25f), 90f + i * 4f);
            Put("old_tyre", street, Down(5.9f, 9.3f, .45f), 70f);
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane).transform;
            sea.SetParent(street, false); sea.position = At(0f, 590f, -5.4f); sea.localScale = new Vector3(200f, 1f, 100f); sea.GetComponent<Renderer>().sharedMaterial = Named("sea");
            Hills(street, At(-150f, 760f, -9f), 3);
            for (var i = 0; i < 4; i++) Lamp(street, Down((i % 2 * 2 - 1) * 5.6f, 1f + i * 8f, 2.7f), 6f, 7f);
        }

        private static void BuildFarm()
        {
            farm = new GameObject("Farm").transform;
            Put("farm", farm, Vector3.zero, 0f);
            var parked = Put("pickup", farm, Farm(4.6f, -4.7f, .02f), 62f); Undress(parked);
            var random = new System.Random(11);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            foreach (var t in new[] { (-7.6f, 2.2f, 1.45f), (9.2f, 3.5f, 1.6f), (-11.5f, -5f, 1.35f), (13f, 12f, 1.7f), (-15f, 14f, 1.8f), (2f, 17f, 1.6f), (-24f, 24f, 2f), (22f, 28f, 2f), (10f, 34f, 2.1f) })
                Put("island_tree_02", farm, Farm(t.Item1, t.Item2, 0f), t.Item1 * 40f).localScale = Vector3.one * t.Item3;
            for (var row = 0; row < 4; row++)
                for (var i = 0; i < 20; i++)
                    Put("lettuce", farm, Farm(-7.0f + row * 1.15f + R(-.05f, .05f), -12.7f + i * .44f + R(-.04f, .04f), .17f), R(0f, 360f)).localScale = Vector3.one * R(.85f, 1.2f);
            var tufts = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/grass_medium_01.fbx").GetComponentsInChildren<MeshFilter>();
            for (var i = 0; i < 6500; i++)
            {
                float x = R(-15f, 15f), y = R(-13f, 9f);
                var yard = x > -6.9f && x < 7.6f && y < .2f; var house = x > -4.7f && x < 4.7f && y > -.1f && y < 6.6f; var bed = x > -7.8f && x < -2.8f && y > -13.2f && y < -3.8f;
                var edge = yard && !bed && (Mathf.PerlinNoise(x * .6f + 9f, y * .6f + 9f) > .69f || y > -.5f && Mathf.Abs(x) > 1.2f || x > 6.4f);
                if (house || bed || yard && !edge) continue;
                var tuft = tufts[random.Next(tufts.Length)];
                var blade = new GameObject("Grass"); blade.transform.SetParent(farm, false);
                blade.transform.SetPositionAndRotation(Farm(x, y, .0f), Quaternion.Euler(0f, R(0f, 360f), 0f) * tuft.transform.rotation);
                blade.transform.localScale = tuft.transform.lossyScale * R(1.0f, 1.9f);
                blade.AddComponent<MeshFilter>().sharedMesh = tuft.sharedMesh; blade.AddComponent<MeshRenderer>().sharedMaterial = Named("grass_medium_01");
            }
            Put("wine_barrel_01", farm, Farm(-4.0f, -.65f, .05f), 0f); Put("wine_barrel_01", farm, Farm(4.05f, -.7f, .05f), 60f);
            Put("potted_plant_02", farm, Farm(-1.35f, -.55f, .04f), 0f); Put("potted_plant_02", farm, Farm(1.4f, -.5f, .04f), 130f);
            Put("wooden_crate_01", farm, Farm(1.6f + .9f, -.75f, .05f), 6f); Put("crate_tomatoes", farm, Farm(2.5f, -.75f, .53f), 12f);
            Put("old_tyre", farm, Farm(5.4f, -.5f, .36f), 65f);
            Hills(farm, Farm(0f, 260f, -6f), 5);
            Lamp(farm, Farm(0f, -.7f, 2.45f), 7f, 9f); Lamp(farm, Farm(-2.75f, .9f, 1.5f), 3f, 4f);
            var hold = Farm(-1.1f, -9.2f, 0f) + Quaternion.LookRotation(Farm(.2f, 0f, 0f) - Farm(-1.1f, -9.2f, 0f)) * new Vector3(0f, 1.0f, .53f);
            var facing = Quaternion.LookRotation(Farm(.2f, 0f, 0f) - Farm(-1.1f, -9.2f, 0f)).eulerAngles.y;
            crate = Put("crate_tomatoes", farm, hold, facing); crateHands = Put("hands_harvest", farm, hold, facing); Put("wine_barrel_01", crate, Vector3.down * 1.02f, 20f);
        }

        private static void Undress(Transform pickup)
        {
            foreach (var r in pickup.GetComponentsInChildren<Renderer>()) if (r.name == "Plates") r.enabled = false;
        }

        private static void Hills(Transform parent, Vector3 at, int seed)
        {
            const int across = 90, along = 12;
            var points = new Vector3[(across + 1) * (along + 1)]; var faces = new int[across * along * 6];
            for (var i = 0; i <= across; i++)
                for (var j = 0; j <= along; j++)
                {
                    float u = i / (float)across, v = j / (float)along;
                    var h = (22f + 60f * Mathf.PerlinNoise(u * 5f + seed, seed) + 16f * Mathf.PerlinNoise(u * 19f, v * 4f + seed)) * Mathf.Sin(v * Mathf.PI * .5f);
                    points[i * (along + 1) + j] = new Vector3((u - .5f) * 900f, h, -v * 160f);
                }
            var n = 0;
            for (var i = 0; i < across; i++)
                for (var j = 0; j < along; j++)
                {
                    int a = i * (along + 1) + j, b = a + along + 1;
                    faces[n++] = a; faces[n++] = b; faces[n++] = a + 1; faces[n++] = b; faces[n++] = b + 1; faces[n++] = a + 1;
                }
            var mesh = new Mesh { vertices = points, triangles = faces }; mesh.RecalculateNormals();
            var hill = new GameObject("Hills", typeof(MeshFilter), typeof(MeshRenderer)); hill.transform.SetParent(parent, false); hill.transform.position = at;
            hill.GetComponent<MeshFilter>().sharedMesh = mesh; hill.GetComponent<MeshRenderer>().sharedMaterial = Named("hill");
        }

        private static void Lamp(Transform parent, Vector3 at, float range, float power)
        {
            var lamp = new GameObject("Lamp light"); lamp.transform.SetParent(parent, false); lamp.transform.position = at;
            var light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.range = range; light.intensity = power; light.color = new Color(1f, .70f, .40f);
            light.shadows = LightShadows.Soft; lamps.Add(lamp);
        }

        private static Transform Put(string model, Transform parent, Vector3 at, float turn)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + model + ".fbx") ?? throw new FileNotFoundException(model);
            var made = (GameObject)UnityEngine.Object.Instantiate(asset, parent);
            made.name = model; made.transform.localPosition = at; made.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            foreach (var renderer in made.GetComponentsInChildren<Renderer>())
            {
                var list = renderer.sharedMaterials;
                for (var i = 0; i < list.Length; i++) list[i] = Named(list[i] == null ? "none" : Regex.Replace(list[i].name, @"\.\d{3}$", string.Empty));
                renderer.sharedMaterials = list;
            }
            return made.transform;
        }

        private static Texture2D Map(string name)
        {
            foreach (var end in new[] { ".jpg", ".png" })
            {
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + name + end);
                if (map != null) return map;
            }
            return null;
        }

        private static Material Named(string name)
        {
            if (materials.TryGetValue(name, out var made)) return made;
            var parts = name.Split('#'); var set = parts[0];
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            materials[name] = m;
            var diff = Map(set + "_diff"); var normal = Map(set + "_normal"); var mask = Map(set + "_mask");
            m.SetFloat("_Smoothness", .25f);
            if (diff != null) m.SetTexture("_BaseMap", diff);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
            if (mask != null)
            {
                m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", .85f);
                m.SetTexture("_OcclusionMap", mask); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", 1f);
            }
            if (parts.Length > 1 && Tints.TryGetValue(parts[1], out var tint)) m.SetColor("_BaseColor", tint);
            void Plain(float r, float g, float b, float smooth, float metal = 0f) { m.SetColor("_BaseColor", new Color(r, g, b)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); }
            void Cut() { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .42f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            void Clear(Color colour) { m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = (int)RenderQueue.Transparent; m.SetColor("_BaseColor", colour); m.SetFloat("_Smoothness", .96f); m.SetOverrideTag("RenderType", "Transparent"); }
            void Glow() { glowing.Add(m); }
            switch (set)
            {
                case "body": m.SetTexture("_BaseMap", Map("green_metal_rust_diff")); m.SetTexture("_BumpMap", Map("green_metal_rust_normal")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", .5f); Plain(.72f, .84f, .68f, .40f, .05f); break;
                case "glass": Plain(.035f, .042f, .05f, .93f); Glow(); break;
                case "UCB_GLASS_CLEAN": Clear(new Color(.30f, .36f, .36f, .10f)); break;
                case "street_lamp_01_glass": Clear(new Color(.9f, .88f, .8f, .35f)); break;
                case "street_lamp_01_bulb": Plain(1f, .95f, .85f, .5f); Glow(); break;
                case "Riverside88_lights": m.SetColor("_BaseColor", new Color(1.5f, 1.5f, 1.5f)); m.SetFloat("_Smoothness", .9f); break;
                case "rough_linen": m.SetTexture("_BaseMap", null); m.SetFloat("_Cull", 0f); m.SetColor("_BaseColor", name.EndsWith("rust") ? new Color(.52f, .24f, .15f) : new Color(.74f, .66f, .50f)); break;
                case "denim_fabric": m.SetTexture("_BaseMap", null); m.SetFloat("_Cull", 0f); m.SetColor("_BaseColor", new Color(.36f, .38f, .40f)); break;
                case "iron": Plain(.045f, .047f, .05f, .42f, .6f); break;
                case "iron_cover": Plain(.13f, .125f, .12f, .4f, .8f); break;
                case "zinc": Plain(.36f, .37f, .37f, .45f, .7f); break;
                case "frame": Plain(.62f, .59f, .52f, .3f); break;
                case "paint_line": Plain(.52f, .42f, .16f, .2f); break;
                case "paint_white": Plain(.55f, .54f, .50f, .2f); break;
                case "tomato": Plain(.76f, .10f, .035f, .74f); break;
                case "calyx": Plain(.32f, .46f, .13f, .2f); m.SetFloat("_Cull", 0f); break;
                case "lettuce": m.SetFloat("_Cull", 0f); m.SetFloat("_Smoothness", .3f); m.SetColor("_BaseColor", new Color(1.1f, 1.1f, .8f)); break;
                case "skin": m.SetColor("_BaseColor", new Color(.92f, .80f, .74f)); m.SetFloat("_Smoothness", .43f); break;
                case "covered_car": m.SetColor("_BaseColor", new Color(.55f, .54f, .50f)); break;
                case "sea": Plain(.02f, .07f, .09f, .86f); m.SetTexture("_BumpMap", Map("lettuce_normal")); break;
                case "hill": Plain(.16f, .19f, .10f, .08f); break;
                case "leafy_grass": m.SetColor("_BaseColor", new Color(.58f, .56f, .38f)); break;
                case "dry_ground_rocks": m.SetColor("_BaseColor", new Color(.80f, .78f, .76f)); break;
                case "grass_medium_01": Cut(); m.SetFloat("_Smoothness", .2f); m.SetColor("_BaseColor", new Color(2.3f, 2.0f, 1.5f)); break;
                case "island_tree_02_leaves": case "potted_plant_02_leaves": case "shrub_sorrel_01": Cut(); m.SetFloat("_Smoothness", .35f); break;
                case "asphalt_02": m.SetColor("_BaseColor", new Color(.80f, .79f, .77f)); break;
            }
            look?.Paint(m, set, parts.Length > 1 ? parts[1] : string.Empty);
            return m;
        }

        private static VolumeProfile Grade(out ColorAdjustments colour, out WhiteBalance white)
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.05f); bloom.intensity.Override(.35f); bloom.scatter.Override(.72f);
            colour = profile.Add<ColorAdjustments>(); colour.contrast.Override(4f); colour.saturation.Override(6f); colour.postExposure.Override(0f);
            profile.Add<DepthOfField>().mode.Override(DepthOfFieldMode.Off); profile.Add<MotionBlur>().intensity.Override(0f);
            white = profile.Add<WhiteBalance>(); white.temperature.Override(0f);
            profile.Add<Vignette>().intensity.Override(.18f);
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 100f; volume.sharedProfile = profile;
            return profile;
        }

        private static void Light(Hour hour, Light sun, ColorAdjustments colour, WhiteBalance white)
        {
            var sky = new Material(Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Sky/" + hour.Sky + ".hdr"));
            sky.SetFloat("_Exposure", hour.SkyLight); sky.SetFloat("_Rotation", Mathf.Repeat(from - hour.SkyLongitude, 360f));
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Custom; RenderSettings.ambientIntensity = 1f; RenderSettings.ambientProbe = Ambient(hour);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = hour.Fog; 
            float a = from * Mathf.Deg2Rad, h = hour.SunHeight * Mathf.Deg2Rad;
            var towards = new Vector3(Mathf.Cos(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Sin(a) * Mathf.Cos(h));
            sun.transform.rotation = Quaternion.LookRotation(-towards); sun.intensity = hour.Sun; sun.color = hour.SunColour;
            colour.postExposure.Override(hour.Exposure); white.temperature.Override(hour.Warmth);
            var sea = Named("sea");
            foreach (var word in new[] { "_SPECULARHIGHLIGHTS_OFF", "_ENVIRONMENTREFLECTIONS_OFF" }) if (hour.Lamps) sea.EnableKeyword(word); else sea.DisableKeyword(word);
            foreach (var lamp in lamps) lamp.SetActive(hour.Lamps);
            foreach (var glow in glowing)
            {
                glow.SetColor("_EmissionColor", hour.Lamps ? new Color(1f, .62f, .28f) * (glow.name == "glass" ? .16f : 7f) : Color.black);
                if (hour.Lamps) glow.EnableKeyword("_EMISSION"); else glow.DisableKeyword("_EMISSION");
            }
            DynamicGI.UpdateEnvironment();
        }

        // Unity works its sky light out in the background, too late for a picture taken at once.
        private static readonly Color[] horizon = new Color[64];

        private static Color Haze(Hour hour, Vector3 view)
        {
            var turn = Mathf.Atan2(view.z, view.x) / (2f * Mathf.PI) - (from - hour.SkyLongitude) / 360f + .5f; var sum = Color.black;
            for (var i = -5; i <= 5; i++) sum += horizon[((int)(turn * 64f) + i + 128) % 64] / 11f * hour.Haze;
            return sum;
        }

        private static SphericalHarmonicsL2 Ambient(Hour hour)
        {
            const int w = 64, h = 32;
            var small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var step = new RenderTexture(512, 256, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { useMipMap = true, autoGenerateMips = true };
            Graphics.Blit(AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Sky/" + hour.Sky + ".hdr"), step); Graphics.Blit(step, small);
            var previous = RenderTexture.active; RenderTexture.active = small;
            var pixels = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true); pixels.ReadPixels(new Rect(0, 0, w, h), 0, 0); pixels.Apply();
            RenderTexture.active = previous;
            var probe = new SphericalHarmonicsL2(); var above = Color.black; var weight = 0f;
            void Add(int x, int y, Color colour)
            {
                float up = ((y + .5f) / h - .5f) * Mathf.PI, round = ((x + .5f) / w - .5f) * 2f * Mathf.PI + (from - hour.SkyLongitude) * Mathf.Deg2Rad;
                var solid = Mathf.Cos(up) * Mathf.PI / h * 2f * Mathf.PI / w;
                probe.AddDirectionalLight(new Vector3(Mathf.Cos(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(round) * Mathf.Cos(up)), colour, solid / Mathf.PI);
            }
            for (var y = h / 2; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = pixels.GetPixel(x, y) * hour.SkyLight; var s = Mathf.Sin(((y + .5f) / h - .5f) * Mathf.PI) * Mathf.Cos(((y + .5f) / h - .5f) * Mathf.PI);
                    above += c * s; weight += s; Add(x, y, c);
                    if (y == h / 2 + 1) horizon[x] = c;
                }
            var ground = (above / weight + hour.SunColour * (hour.Sun * .3f * Mathf.Sin(hour.SunHeight * Mathf.Deg2Rad))) * new Color(.24f, .20f, .155f);
            for (var y = 0; y < h / 2; y++) for (var x = 0; x < w; x++) Add(x, y, ground);
            Debug.Log("[Corner] " + hour.Name + " sky light " + above / weight + " ground " + ground);
            return probe;
        }

        private static float from;
        private static ReflectionProbe probe;

        private static void Reflect(Vector3 at, Hour hour, string folder)
        {
            if (probe == null)
            {
                probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Custom; probe.size = Vector3.one * 400f; probe.resolution = 256; probe.hdr = true; probe.nearClipPlane = .1f; probe.farClipPlane = 600f;
            }
            probe.transform.position = at;
            var path = Root + "Sky/probe.exr";
            probe.customBakedTexture = null;
            if (!Lightmapping.BakeReflectionProbe(probe, path)) { Debug.LogWarning("[Corner] no reflections at " + at); return; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
        }

        private static void Save(RenderTexture from, string path)
        {
            var previous = RenderTexture.active; RenderTexture.active = from;
            var picture = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0); picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, picture.EncodeToJPG(93)); UnityEngine.Object.DestroyImmediate(picture);
            Debug.Log("[Corner] " + path);
        }

        private static void Import()
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Textures", Root + "Sky" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.userData == "corner") continue;
                importer.userData = "corner"; importer.anisoLevel = 8;
                if (path.Contains("_normal")) importer.textureType = TextureImporterType.NormalMap;
                if (path.Contains("_mask")) { importer.sRGBTexture = false; importer.alphaIsTransparency = false; }
                if (path.EndsWith(".png", StringComparison.Ordinal) && path.Contains("_diff")) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = .42f; }
                if (path.EndsWith(".hdr", StringComparison.Ordinal)) { importer.wrapModeU = TextureWrapMode.Repeat; importer.wrapModeV = TextureWrapMode.Clamp; importer.mipmapEnabled = false; }
                importer.SaveAndReimport();
            }
        }
    }
}
