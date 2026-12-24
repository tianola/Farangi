using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Ledge
{
    public static partial class LedgeBuild
    {
        private static void Life()
        {
            Loose("crank", "Crank", At(-3.28f, -2.09f, 1.10f), Quaternion.identity); Loose("sheave", "Sheave", At(-3.85f, -3.17f, 2.2f), Quaternion.identity); Loose("sheave", "Sheave opposite", new Vector3(3.85f, 2.2f, Gorge - 3.17f), Quaternion.identity);
            Loose("briki", "Briki", At(-.95f, .62f, .945f), Quaternion.identity); Loose("embers", "Embers", At(-.55f, .62f, .975f), Quaternion.identity); Loose("embers", "Stove coals", At(-1.84f, 2.14f, .64f), Quaternion.identity).localScale = new Vector3(1.85f, 2.2f, 1.85f);
            Loose("flap", "Flap", At(0f, -.04f, 2.34f), Quaternion.Euler(-18f, 0f, 0f)); Loose("door", "Door", At(2.19f, .05f, 0f), Quaternion.Euler(0f, -100f, 0f)); Loose("cabin", "Cabin", new Vector3(-9f, 9.6f, 15f), Quaternion.identity);
            Loose("log", "Log", At(-1.95f, 2.72f, .32f), Quaternion.identity); Loose("spoon", "Spoon", At(.1f, .6f, 1.1f), Quaternion.identity);
            var kinds = new[] { "person_smoke", "person_arms", "person_rail", "person_sit" }; var k = 0;
            foreach (var h in layout.houses.Where(h => h.at[1] < -30f && Mathf.Abs(h.at[0]) < 19f && h.at[2] > -12f && h.at[2] < 11f).Where((h, i) => i % 4 == 1).Take(9)) { var kind = kinds[k++ % 4]; Loose(kind, kind + k, At(h.at[0], h.at[1], h.at[2]) + Quaternion.Euler(0f, -h.turn, 0f) * new Vector3((k % 3 - 1) * .8f, 0f, .62f), Quaternion.Euler(0f, -h.turn + (k % 5 - 2) * 14f, 0f)); }

            // The basket hangs from its hook, so that is where its pivot goes.
            var hook = new GameObject("Basket").transform; hook.SetParent(moving, false); hook.position = At(-3.85f, -3.17f, 1.96f); Loose("sling", "Sling", At(-3.85f, -3.17f, 1.17f), Quaternion.identity).SetParent(hook, true); named["basket"].position = At(-3.85f, -3.17f, 1.17f); named["basket"].SetParent(hook, true); named["hook"] = hook;
            Loose("note", "Basket note", At(-3.80f, -3.13f, 1.262f), Quaternion.Euler(8f, 24f, 0f)).SetParent(hook, true); var coins = new GameObject("Coins").transform; coins.SetParent(hook, false); coins.position = At(-3.92f, -3.20f, 1.245f); for (var i = 0; i < 2; i++) Put("coin", coins, new Vector3(i * .031f, i * .001f, i * .012f), Quaternion.Euler(i * 7f, 0f, i * 5f)); named["Coins"] = coins;
            foreach (var (name, parent, high) in new[] { ("Briki top", "Briki", .046f), ("Cup top", "cup", .036f) }) { var top = Loose("disc", name, Vector3.zero, Quaternion.identity, named[parent]); top.localPosition = Vector3.up * high; top.localScale = new Vector3(.0315f, 1f, .0315f); }
            var pan = Loose("embers", "Pan coals", Vector3.zero, Quaternion.identity, named["pan"]); pan.localPosition = Vector3.up * .012f; pan.localScale = Vector3.one * .62f;
        }

        private static Vector4 End(float x, float y, float z, float sag = 0f) { var p = At(x, y, z); return new Vector4(p.x, p.y, p.z, sag); }
        private static readonly Vector4[] Links = { End(21f, 2f, 6f, 2.2f), End(24f, -36f, 8.5f), End(-27f, 1f, -7.5f, 2.6f), End(-24f, -37f, -5f), End(-41f, 3f, 15f, 2.8f), End(-46f, -39f, 13f), End(47f, 4f, -12f, 2.4f), End(43f, -34f, -15f) };

        private static Light Small(string name, Transform parent, Vector3 at, float range, float power, Color colour, bool shadow) { var l = Lamp(name, parent, parent.TransformPoint(at), range, power, LightmapBakeType.Realtime, shadow, colour); return l; }

        private static void Player(LedgeAir air)
        {
            var camera = new GameObject("Eyes").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.gameObject.AddComponent<AudioListener>(); camera.transform.position = At(-.45f, 1.42f, 1.64f); camera.transform.rotation = Quaternion.identity; camera.nearClipPlane = .04f; camera.farClipPlane = 260f; camera.fieldOfView = 66f; camera.allowHDR = true;
            var extra = camera.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = true; extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; extra.antialiasingQuality = AntialiasingQuality.High; extra.requiresDepthTexture = true; extra.requiresColorTexture = false;
            var volume = new GameObject("Grade").AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 100f; volume.sharedProfile = Grade();

            var life = new GameObject("Life of the town").AddComponent<LedgeTown>(); life.Cabin = named["Cabin"]; life.Puff = LedgeMaterial("puff", "Ledge/Puff"); life.Bird = LedgeMaterial("bird", "Universal Render Pipeline/Lit", m => { m.SetColor("_BaseColor", new Color(.03f, .03f, .035f)); m.SetFloat("_Smoothness", .2f); });
            life.Steps = Enumerable.Range(0, 8).Select(i => Model("walk_" + i).GetComponentInChildren<MeshFilter>().sharedMesh).ToArray(); life.StepMaterials = Model("walk_0").GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(m => LedgeMaterials.Named(m.name)).ToArray();
            life.Bridges = Links; life.Chimneys = layout.houses.Where(h => h.at[1] < -20f && Mathf.Abs(h.at[0]) < 34f && h.at[2] > -16f && h.at[2] < 20f).Where((h, i) => i % 9 == 3).Take(12).Select(h => At(h.at[0], h.at[1] - 2.2f, h.at[2] + 7.4f)).ToArray();

            var game = new GameObject("Game").AddComponent<LedgeGame>(); game.Eyes = camera; game.Air = air; game.Town = life; var hands = new GameObject("Hands").transform; hands.SetParent(camera.transform, false); game.Hands = hands.gameObject.AddComponent<LedgeHands>();
            game.Hands.Grip = Loose("hand_grip", "Hand", Vector3.zero, Quaternion.identity, hands); game.Hands.OpenHand = Loose("hand_open", "Open hand", Vector3.zero, Quaternion.identity, hands); game.Hands.Grip.gameObject.SetActive(false); game.Hands.OpenHand.gameObject.SetActive(false);
            game.Print = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/GFSDidot-Regular.ttf"); game.Hand = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/Mynerve-Regular.ttf"); game.Sheet = Paper();
            game.Log = named["Log"]; game.Pan = named["pan"]; game.PanCoals = named["Pan coals"]; game.Briki = named["Briki"]; game.BrikiTop = named["Briki top"]; game.Cup = named["cup"]; game.CupTop = named["Cup top"]; game.Lantern = named["lantern"]; game.Glasses = named["binoculars"]; game.Water = named["water"]; game.Coffee = named["coffee"]; game.Sugar = named["sugar"]; game.Spoon = named["Spoon"]; game.Tray = named["tray"]; game.TrayCoals = named["Embers"]; game.Stove = named["stove"]; game.StoveCoals = named["Stove coals"];
            game.Basket = named["hook"]; game.BasketNote = named["Basket note"]; game.Coin = named["Coins"]; game.Crank = named["Crank"]; game.SheaveNear = named["Sheave"]; game.SheaveFar = named["Sheave opposite"]; game.Phone = named["phone"]; game.Radio = named["radio"]; game.Switch = named["switch"]; game.Chair = named["chair"]; game.Sling = named["Sling"]; game.Kettle = named["kettle"]; game.Chess = named["chess"]; game.LampBody = named["lamp"];
            game.RoomLamp = named["Room lamp light"].GetComponent<Light>(); game.StoveLight = named["Stove light"].GetComponent<Light>(); game.CoalLight = named["Coal light"].GetComponent<Light>(); game.LanternLight = Small("Lantern light", game.Lantern, new Vector3(0f, .13f, 0f), 7f, 2f, new Color(1f, .62f, .30f), true); game.PhoneLight = Small("Phone light", game.Phone, new Vector3(0f, .1f, -.3f), 2.0f, .40f, new Color(1f, .25f, .15f), false); game.PhoneLight.enabled = false; game.LanternLight.enabled = false;
            game.AcrossLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.name == "Opposite light").ToArray(); game.Coals = LedgeMaterials.Named("embers"); game.Mixture = LedgeMaterials.Named("surface"); game.LampGlow = LedgeMaterials.Named(game.LampBody.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).First(m => m.name.EndsWith("lamp_glass")).name);
            foreach (var (name, up) in new[] { ("person_low", false), ("person_high", true) }) { var p = Loose(name, name, new Vector3(.45f, 0f, Gorge - 2.35f), Quaternion.Euler(0f, 180f, 0f)); var l = Small("Their light", p, up ? new Vector3(-.30f, 1.95f, .12f) : new Vector3(-.32f, .62f, .1f), 5f, 3f, new Color(1f, .62f, .30f), false); air.Halos = air.Halos.Append(l.transform).ToArray(); air.HaloColours = air.HaloColours.Append(new Color(1f, .58f, .26f) * .022f).ToArray(); if (up) game.StrangerUp = p.gameObject; else game.StrangerDown = p.gameObject; p.gameObject.SetActive(false); }
            air.Halos = air.Halos.Append(game.LanternLight.transform).ToArray(); air.HaloColours = air.HaloColours.Append(new Color(1f, .58f, .26f) * .0022f).ToArray();
        }

        private static Sprite Paper()
        {
            var path = Folder + "note.png"; var t = (TextureImporter)AssetImporter.GetAtPath(path); if (t.textureType != TextureImporterType.Sprite) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Everything the hand can hold, photographed in front of the eyes.
        private static void Holds()
        {
            var args = Environment.GetCommandLineArgs(); var at = Array.IndexOf(args, "-ledgeShots"); if (at < 0) return; var game = UnityEngine.Object.FindAnyObjectByType<LedgeGame>(); var hands = game.Hands; var eyes = game.Eyes.transform; var home = (eyes.position, eyes.rotation); eyes.SetPositionAndRotation(At(.2f, 1.45f, 1.64f), Quaternion.Euler(12f, 0f, 0f)); var target = new RenderTexture(960, 540, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var sheet = new Texture2D(1920, 1620, TextureFormat.RGB24, false); var i = 0; game.Eyes.fieldOfView = 66f;
            foreach (var h in LedgeHands.Holds)
            {
                var thing = h.Item == LedgeItem.Log ? game.Log : h.Item == LedgeItem.Pan ? game.Pan : h.Item == LedgeItem.Briki ? game.Briki : h.Item == LedgeItem.Cup ? game.Cup : h.Item == LedgeItem.Lantern ? game.Lantern : game.Glasses; var was = (thing.position, thing.rotation);
                thing.SetPositionAndRotation(eyes.TransformPoint(h.At), eyes.rotation * Quaternion.Euler(-12f, 0f, 0f) * Quaternion.Euler(h.Turn)); var hand = h.Open ? hands.OpenHand : hands.Grip; hands.Grip.gameObject.SetActive(!h.Open); hands.OpenHand.gameObject.SetActive(h.Open); hand.SetPositionAndRotation(thing.position + thing.rotation * h.HandAt, eyes.rotation * Quaternion.Euler(-12f, 0f, 0f) * Quaternion.Euler(h.HandTurn));
                for (var k = 0; k < 2; k++) RenderPipeline.SubmitRenderRequest(game.Eyes, new RenderPipeline.StandardRequest { destination = target }); var previous = RenderTexture.active; RenderTexture.active = target; sheet.ReadPixels(new Rect(0, 0, 960, 540), i % 2 * 960, (2 - i / 2) * 540); RenderTexture.active = previous; i++; thing.SetPositionAndRotation(was.position, was.rotation);
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(args[at + 1], "in-holds.jpg"), sheet.EncodeToJPG(92)); hands.Grip.gameObject.SetActive(false); hands.OpenHand.gameObject.SetActive(false); eyes.SetPositionAndRotation(home.position, home.rotation);
        }
    }
}
