using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    // Plays the whole piece by itself, through the same hands and eyes as a person. -ledgeBot, with -ledgePictures <folder> for photographs.
    public sealed class LedgeBot : MonoBehaviour
    {
        private LedgeGame game; private LedgeInput now; private string folder; private int shots, frames; private float slowest, began;

        public static void FromCommandLine(LedgeGame game)
        {
            var args = Environment.GetCommandLineArgs(); if (Array.IndexOf(args, "-ledgeBot") < 0) return; var bot = game.gameObject.AddComponent<LedgeBot>(); bot.game = game; game.Pilot = () => { var was = bot.now; bot.now = new LedgeInput(); return was; };
            var at = Array.IndexOf(args, "-ledgePictures"); if (at >= 0) { bot.folder = args[at + 1]; Directory.CreateDirectory(bot.folder); }
        }

        private static void Say(string text) => Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", "[Ledge] bot: " + text);
        private void Update() { if (Time.timeSinceLevelLoad > 4f) { frames++; if (began == 0f) began = Time.realtimeSinceStartup; slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); } }

        private IEnumerator Shot(string name) { if (folder == null) yield break; yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(folder, (++shots).ToString("00") + "-" + name + ".png")); yield return null; yield return null; }

        private IEnumerator Until(string what, Func<bool> done, float limit = 40f) { for (var t = 0f; !done(); t += Time.deltaTime) { if (t > limit) { Say("STUCK " + what + ", step " + game.Day.Step + ", holding " + game.Hands.Item + ", at " + game.Place + ", under " + (game.Under == null ? "nothing" : game.Under.Name)); Application.Quit(1); yield return new WaitForSeconds(5f); } yield return null; } }

        private IEnumerator Go(params Vector2[] ways)
        {
            foreach (var way in ways)
            {
                for (var t = 0f; (game.Place - way).magnitude > .07f; t += Time.deltaTime)
                {
                    if (t > 8f) { Say("cannot walk to " + way + ", standing at " + game.Place); break; }
                    var by = way - game.Place; var world = new Vector3(-by.x, 0f, -by.y).normalized; var local = Quaternion.Euler(0f, -game.Yaw, 0f) * world; now.Move = new Vector2(local.x, local.z) * Mathf.Min(1f, by.magnitude * 5f + .2f); yield return null;
                }
            }
        }

        private IEnumerator Face(Vector3 at, float speed = 5f)
        {
            for (var t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                var to = at - game.Eyes.transform.position; var yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; var pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; var k = 1f - Mathf.Exp(-Time.deltaTime * speed); game.Yaw += Mathf.DeltaAngle(game.Yaw, yaw) * k; game.Pitch = Mathf.Clamp(game.Pitch + (pitch - game.Pitch) * k, -78f, 78f);
                if (Mathf.Abs(Mathf.DeltaAngle(game.Yaw, yaw)) < .4f && Mathf.Abs(pitch - game.Pitch) < .4f) break; yield return null;
            }
        }

        private LedgeGame.Spot Find(string name) => game.Spots.Find(s => s.Name == name);

        private IEnumerator Use(string name, bool look = true)
        {
            yield return Until("waiting for free hands before " + name, () => !game.Hands.Busy && !game.Hud.Reading); var spot = Find(name); if (look) yield return Face(spot.At()); yield return null;
            yield return Until("reach " + name, () => game.Under == spot, 4f); now.Use = true; yield return null; yield return null; yield return Until("hands after " + name, () => !game.Hands.Busy);
        }

        private IEnumerator Turn(LedgeStep after) { yield return Face(game.Crank.position); yield return Until("crank", () => { now.Hold = true; return game.Day.Step == after; }, 14f); }

        private static readonly Vector2 stove = new Vector2(-1.22f, 1.75f), counter = new Vector2(-.45f, 1.20f), basket = new Vector2(-3.0f, -1.85f), inside = new Vector2(1.7f, .95f), door = new Vector2(1.7f, -.35f), deck = new Vector2(0f, -1.35f);

        private IEnumerator Coffee(LedgeOrder order, bool pictures)
        {
            yield return Go(door, inside, new Vector2(.6f, 1.2f), counter); yield return Use("briki"); yield return Go(new Vector2(.05f, 1.2f)); if (pictures) yield return Shot("briki");
            yield return Use("water"); if (pictures) { yield return new WaitForSeconds(.8f); yield return Shot("water"); } yield return Until("water", () => game.Brew.Water); yield return new WaitForSeconds(.6f); yield return Use("coffee"); if (pictures) { yield return new WaitForSeconds(.45f); yield return Shot("coffee"); } yield return Until("coffee", () => game.Brew.Coffee == 1); yield return new WaitForSeconds(.9f);
            for (var i = 0; i < order.Sugar; i++) { yield return Use("sugar"); var want = i + 1; yield return Until("sugar", () => game.Brew.Sugar == want); yield return new WaitForSeconds(.9f); }
            yield return Go(counter); yield return Use("tray"); yield return Until("on the coals", () => game.OnCoals); if (pictures) { yield return new WaitForSeconds(5f); yield return Shot("hovoli"); } yield return Face(game.Briki.position); yield return Until("it rises", () => game.Brew.Foam > .66f); if (pictures) yield return Shot("rises"); yield return Use("briki"); yield return Go(new Vector2(-.8f, 1.2f)); yield return Use("cup"); if (pictures) { yield return new WaitForSeconds(1.2f); yield return Shot("serve"); }
            yield return Until("poured", () => game.CupReady); yield return new WaitForSeconds(1f); if (pictures) yield return Shot("cup");
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true; yield return new WaitForSeconds(2.2f); yield return Shot("start"); yield return Go(stove); yield return Use("logs"); yield return Shot("log"); yield return Use("stove"); yield return Until("fire", () => game.Day.Step == LedgeStep.Coals); Say("the stove burns"); yield return new WaitForSeconds(5f); yield return Shot("stove");
            yield return Go(new Vector2(-1.35f, 1.3f)); yield return Use("pan"); yield return Use("stove"); yield return Shot("pan"); yield return Go(counter); yield return Use("tray"); yield return Until("coals", () => game.Day.Step == LedgeStep.Fetch); Say("the coals are on the tray"); yield return Until("bell", () => game.Heat > .9f); yield return Shot("coals");
            for (var n = 0; n < 3; n++)
            {
                var order = LedgeDay.Orders[n]; if (n == 0) { yield return Go(new Vector2(.6f, 1.2f), inside, door, deck); yield return Face(new Vector3(6f, 1f, 34f)); yield return Shot("deck"); }
                yield return Go(basket); yield return new WaitForSeconds(2f); if (n == 2) yield return Until("the second bell", () => game.Day.Step == LedgeStep.Fetch); yield return Turn(LedgeStep.Read); if (n == 0) { yield return Face(game.Basket.position + Vector3.down * .6f); yield return Shot("basket"); } for (var i = 0; i < 4 && game.Day.Step == LedgeStep.Read; i++) { yield return Use("basket"); if (!game.Hud.Reading) { yield return new WaitForSeconds(.4f); continue; } yield return new WaitForSeconds(1.2f); yield return Shot("note-" + (n + 1) + "-" + i); now.Use = true; yield return null; yield return null; } yield return Until("note read", () => game.Day.Step == LedgeStep.Brew, 3f); Say("note " + (n + 1) + " read"); yield return Go(new Vector2(-1.5f, -1.4f), deck);
                yield return Coffee(order, n == 0); Say("coffee " + (n + 1) + " ready"); yield return Use("cup"); yield return Go(new Vector2(.6f, 1.2f), inside, door, deck);
                if (order.Own) break; yield return Go(basket); yield return Use("basket"); yield return Until("cup in the basket", () => game.Day.Step == LedgeStep.Send); if (n == 0) yield return Shot("cup-in-basket"); yield return Turn(LedgeStep.Wait); yield return Face(new Vector3(n == 0 ? 7.4f : -7.2f, 5f, 33f)); yield return Until("an answer", () => game.ReplyWaiting); yield return Shot("window-" + (n + 1)); Say("window " + (n + 1) + " lit");
                if (n != 1) continue; yield return Until("the phone", () => game.Day.Step == LedgeStep.Phone); yield return new WaitForSeconds(2f); yield return Go(new Vector2(1.05f, -1.05f)); yield return Face(game.Phone.position); yield return Shot("phone"); yield return Use("phone"); yield return Until("phone answered", () => game.Day.Step == LedgeStep.Fetch); Say("phone answered"); yield return Go(deck);
            }
            yield return Go(new Vector2(-.3f, -2.1f)); yield return Face(new Vector3(-.45f, 1.4f, 31f)); yield return Use("mouth", false); yield return Until("drunk", () => game.Day.Step == LedgeStep.Lamp, 12f); yield return new WaitForSeconds(1.5f); yield return Shot("stranger"); Say("someone stands across"); yield return Go(door, inside, new Vector2(.6f, 1.2f), new Vector2(-1.35f, 1.2f)); yield return Use("lantern"); yield return Go(new Vector2(.6f, 1.2f), inside, door, deck, new Vector2(-.3f, -2.1f)); yield return Face(new Vector3(-.45f, 1.4f, 31f)); yield return Use("rail", false); yield return new WaitForSeconds(3f); yield return Shot("lanterns"); yield return Until("they answer", () => game.Day.Step == LedgeStep.Lower); yield return Use("rail", false); yield return Until("the end", () => game.Day.Step == LedgeStep.End); yield return new WaitForSeconds(1f); yield return Shot("lowered"); yield return Until("the last bell", () => game.Ended); yield return new WaitForSeconds(3f); yield return Shot("end");
            Say($"finished in {Time.timeSinceLevelLoad:0} s, {frames / (Time.realtimeSinceStartup - began):0} frames a second, slowest {slowest * 1000f:0} ms"); Application.Quit(0);
        }
    }
}
