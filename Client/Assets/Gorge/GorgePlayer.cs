using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Plays the built game without a person. -gorgeDay farmer|courier|explorer|diver lives whole days ([-gorgeDays n] [-gorgeSpeed n] [-gorgeWish cut|tug]);
    /// -gorgeFriend name -gorgeServer address -gorgeCode file [-gorgeFound] lives a day on a shared farm (Art/Gorge/friends.ps1);
    /// -gorgeThumbs does it by touching the glass;
    /// -gorgeHands walks to each thing and uses it with real key presses. Both take [-gorgePictures folder].
    /// </summary>
    public sealed class GorgePlayer : MonoBehaviour
    {
        private GorgeClient _client; private string _folder; private int _wrong, _shots; private readonly List<float> _frames = new List<float>(); private IEnumerator<GorgeInput> _walk; private GorgeBot _bot; private float _took; private string _scene; private int _under, _looked, _rode, _adrift;
        private GorgeGame Game => _client.Link.Game; private PlayerState Me => Game.Find(_client.Link.Me); private GorgeState State => Game.State;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (!GorgeClient.Has("-gorgeDay") && !GorgeClient.Has("-gorgeHands") && !GorgeClient.Has("-gorgeFriend") && !GorgeClient.Has("-gorgeThumbs")) return; var c = FindAnyObjectByType<GorgeClient>(); if (c == null) return; var p = c.gameObject.AddComponent<GorgePlayer>(); p._client = c; p._folder = GorgeClient.Arg("-gorgePictures"); if (p._folder != null) Directory.CreateDirectory(p._folder);
        }

        private void Check(bool ok, string what) { Debug.Log($"[Gorge] {(ok ? "ok" : "WRONG")} {what}"); if (!ok) _wrong++; }
        private IEnumerator Start() { QualitySettings.vSyncCount = 0; yield return new WaitForSecondsRealtime(3f); _bot = new GorgeBot(Game, _client.Link.Me) { Style = GorgeClient.Arg("-gorgeDay") ?? GorgeBot.Courier, Wish = GorgeClient.Arg("-gorgeWish") }; yield return GorgeClient.Has("-gorgeFriend") ? Friend() : GorgeClient.Has("-gorgeDay") ? Days() : GorgeClient.Has("-gorgeThumbs") ? Thumbs() : Hands(); Rates(); Debug.Log($"[Gorge] done, {_wrong} wrong, {_shots} pictures"); Application.Quit(_wrong == 0 ? 0 : 3); }

        private void Update() { if (Time.unscaledTime > 4f) _frames.Add(Time.unscaledDeltaTime); }
        private void Rates() { var s = _frames.OrderBy(v => v).ToArray(); if (s.Length > 20) Debug.Log($"[Gorge] {s.Length} frames, middle {1f / s[s.Length / 2]:0} fps, slow twentieth {1f / s[s.Length * 95 / 100]:0} fps, slow hundredth {1f / s[s.Length * 99 / 100]:0} fps, slowest {s[^1] * 1000f:0} ms, {Screen.width}x{Screen.height}, drawn at {((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).renderScale:0.00}"); }
        private IEnumerator Picture(string name) { yield return new WaitForEndOfFrame(); if (_folder == null) yield break; var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_folder, $"{++_shots:00}-{name}.png"), t.EncodeToPNG()); Destroy(t); }

        // The body must be in the picture and stand on something that is drawn.
        private void Watch()
        {
            var b = Me.body; var self = _client.Look.Actor(_client.Link.Me); if (self == null) return; if (b.mode == Mode.Ride) { _rode++; var car = _client.Look.Part("car/" + b.on); if (car == null || (car.transform.position - self.transform.position).magnitude > .7f) _adrift++; } if (b.mode != Mode.Walk) return; _looked++; if (Physics.Raycast(self.At + Vector3.up * .9f, Vector3.down, out var hit, 3f)) { if (Mathf.Abs(hit.point.y - self.At.y) > .35f) { _under++; if (_under < 12) Debug.Log($"[Gorge] stands {self.At.y - hit.point.y:0.00} m off the {hit.collider.transform.parent.name}/{hit.collider.name} at {self.At}"); } } else { _under++; if (_under < 12) Debug.Log($"[Gorge] nothing under {self.At}"); }
        }

        private string Scene() { var b = Me.body; var y = b.y; return b.mode + " " + (y > -1f ? (b.x > 8f && b.z < -14f ? "house" : b.x < -8f && b.z < -10f ? "field" : "farm") : y > -14f ? "stairs" : y > -20f ? b.z > 24f ? "across" : "square" : y > -38f ? b.z > 24f ? "far town" : "lane" : y > -60f ? b.z > 24f ? "far fronts" : "fronts" : y > -80f ? "low" : y > -118f ? "forest " + (int)(-y / 5f) : y > -158f ? "stage " + (int)(-y / 6f) : y > -180f ? "sea " + (b.x < -8f ? "west" : b.x > 14f ? "east" : "middle") : "bottom"); }

        private IEnumerator Days()
        {
            var days = int.Parse(GorgeClient.Arg("-gorgeDays") ?? "1"); _client.Speed = int.Parse(GorgeClient.Arg("-gorgeSpeed") ?? "4");
            for (var d = 0; d < days; d++)
            {
                var day = State.day; var plan = _bot.Day().GetEnumerator(); var over = false; _client.Puppet = () => { if (over) return new GorgeInput { yaw = Me.body.yaw }; if (!plan.MoveNext()) { over = true; return new GorgeInput { yaw = Me.body.yaw }; } return plan.Current; };
                var began = Time.unscaledTime; while (!over && Time.unscaledTime - began < 900f)
                {
                    Watch(); if (_client.Hud.Reading) { yield return new WaitForSecondsRealtime(1f); yield return Picture("note"); _client.Hud.Close(); } var s = Scene(); if (s != _scene) { _scene = s; _took = Time.unscaledTime + 1.2f; } if (_took > 0f && Time.unscaledTime > _took) { _took = 0f; if (Scene() == _scene) yield return Picture(_scene.Replace(' ', '-').ToLowerInvariant()); } yield return null;
                }
                Check(over && State.day == day + 1, $"day {day} ended after {(Time.unscaledTime - began):0} s, {State.coins} coins, {_bot.Parcels} parcels, {_bot.Finds} finds"); 
            }
            Check(_bot.Trouble.Count == 0, "no trouble " + string.Join("; ", _bot.Trouble)); Check(_under * 50 < _looked, $"the feet are on what is drawn, {_under} of {_looked} frames off"); Check(_adrift == 0, $"riders stand in what carries them, {_adrift} of {_rode} frames off");
        }

        // ---- with a friend, through the real server ----

        // The bot wants its answer at once, so for once the picture waits for the network.
        private GorgeReply Ask(GorgeAct act) { var with = (GorgeTogether)_client.Link; GorgeReply? r = null; with.Do(act, x => r = x); for (var t = 0; t < 400 && r == null; t++) { System.Threading.Thread.Sleep(5); with.Pump(Time.unscaledTime); } return r ?? GorgeReply.No("no.link"); }

        private IEnumerator Friend()
        {
            var file = GorgeClient.Arg("-gorgeCode"); var founds = GorgeClient.Has("-gorgeFound"); var name = GorgeClient.Arg("-gorgeFriend"); IEnumerator Until(System.Func<bool> so, float limit) { var end = Time.unscaledTime + limit; while (!so() && Time.unscaledTime < end) yield return null; }
            if (!founds) yield return Until(() => File.Exists(file), 60f); Check(_client.Call(GorgeClient.Arg("-gorgeServer"), founds ? null : File.ReadAllText(file), name), "calls the server"); yield return Until(() => !_client.Link.Alone, 15f); if (_client.Link.Alone) { Check(false, "is let in: " + _client.Hud.Line); yield break; }
            var with = (GorgeTogether)_client.Link; if (founds) File.WriteAllText(file, with.Farm); yield return Until(() => Game.Here.Count() == 2, 60f); Check(Game.Here.Count() == 2, "two on one farm: " + string.Join(", ", Game.Here.Select(p => p.name))); _bot = new GorgeBot(Game, with.Me, Ask) { Style = founds ? GorgeBot.Farmer : GorgeBot.Courier, Patience = 30 * 600 }; var other = Game.Here.First(p => p.key != with.Me);
            yield return Go(founds ? "well" : "soil1"); yield return Until(() => (Game.Find(other.key).body.At - Me.body.At).Length < 9f, 40f); yield return new WaitForSecondsRealtime(1.5f); var d = Game.Find(other.key).body.At - Me.body.At; _client.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; _client.Pitch = 6f; yield return new WaitForSecondsRealtime(1.2f); Check(_client.Look.Actor(other.key) != null && (_client.Look.Actor(other.key).At - _client.Look.Actor(with.Me).At).magnitude < 12f, "sees the friend"); yield return Picture("friend");
            _client.Pause(); _client.Hud.Press(0); yield return new WaitForSecondsRealtime(.4f); yield return Picture("company"); var clock = State.clock; yield return new WaitForSecondsRealtime(.6f); Check(State.clock > clock, "the shared day does not wait for a menu"); _client.Hud.Close();
            with.Cut(); yield return Until(() => with.Broken, 5f); Check(with.Broken, "the line is cut"); yield return Until(() => !with.Broken, 20f); Check(!with.Broken && !_client.Link.Alone && Game.Here.Count() == 2, "and comes back"); yield return Days(); Debug.Log($"[Gorge] corrected {with.Guest.Corrections} times, at most {with.Guest.Corrected:0.00} m"); Check(with.Guest.Corrected < 1.5f, "the host and the screen agree about the own steps"); yield return new WaitForSecondsRealtime(3f); Check(State.players.Count == 2, "both are still written down");
        }

        // ---- the glass ----

        private static void Finger(int id, Vector2 at, UnityEngine.InputSystem.TouchPhase phase, Vector2 delta = default) => InputSystem.QueueStateEvent(Touchscreen.current, new TouchState { touchId = id, position = at, delta = delta, phase = phase });
        private static IEnumerator Drag(int id, Vector2 from, Vector2 to, float hold) { Finger(id, from, UnityEngine.InputSystem.TouchPhase.Began); yield return null; yield return null; var last = from; for (var i = 1; i <= 8; i++) { var at = Vector2.Lerp(from, to, i / 8f); Finger(id, at, UnityEngine.InputSystem.TouchPhase.Moved, at - last); last = at; yield return null; } yield return new WaitForSecondsRealtime(hold); Finger(id, to, UnityEngine.InputSystem.TouchPhase.Ended); yield return new WaitForSecondsRealtime(.3f); }
        private static IEnumerator Tap(Vector2 at) { Finger(9, at, UnityEngine.InputSystem.TouchPhase.Began); yield return new WaitForSecondsRealtime(.08f); Finger(9, at, UnityEngine.InputSystem.TouchPhase.Ended); yield return new WaitForSecondsRealtime(.35f); }

        private IEnumerator Thumbs()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Touchscreen>().MakeCurrent(); yield return new WaitForSecondsRealtime(.5f);
            float w = Screen.width, h = Screen.height; Vector2 left = new Vector2(w * .16f, h * .28f), right = new Vector2(w * .62f, h * .6f); yield return Tap(right); Check(_client.Touch.On, "the thumbs come with the first touch"); Check(_client.Touch.Drawn, "and they are drawn"); yield return Go("well"); yield return Picture("thumbs");
            var yaw = _client.Yaw; yield return Drag(2, right, right + new Vector2(w * .12f, 0f), .05f); Check(Mathf.DeltaAngle(yaw, _client.Yaw) > 8f, $"the right thumb turns the view, {Mathf.DeltaAngle(yaw, _client.Yaw):0} degrees");
            foreach (var (name, side, way) in new[] { ("up", 0f, Vector2.up), ("down", 180f, Vector2.down), ("left", -90f, Vector2.left), ("right", 90f, Vector2.right) }) { var from = Me.body.At; yield return Drag(1, left, left + way * h * .08f, .6f); var gone = Me.body.At - from; var turned = Mathf.Atan2(gone.x, gone.z) * Mathf.Rad2Deg; Check(new Vector2(gone.x, gone.z).magnitude > .4f && Mathf.Abs(Mathf.DeltaAngle(turned, _client.Yaw + side)) < 40f, $"the left thumb walks {name}, {new Vector2(gone.x, gone.z).magnitude:0.0} m"); }
            yield return Go("soil1"); var use = _client.Touch.Spot("Use"); Check(_client.Offer?.Verb == "sow", "the soil offers " + _client.Offer?.Verb); yield return Tap(use); Check(State.beds[0].crop != null, "the large button sows"); yield return Tap(_client.Touch.Spot("Καλάθι")); Check(_client.Hud.Open, "the basket opens"); yield return Picture("basket"); yield return Tap(_client.Hud.RowAt(_client.Hud.Rows - 1)); Check(!_client.Hud.Open, "a touched row closes it");
            yield return Go("basket"); yield return Tap(_client.Touch.Spot("Use")); Check(_client.Hud.Reading, "a note opens"); yield return Tap(new Vector2(w * .5f, h * .5f)); Check(!_client.Hud.Reading, "a touch folds it"); yield return Tap(_client.Touch.Spot("Μενού")); Check(_client.Paused, "the menu opens"); yield return Picture("menu"); yield return Tap(_client.Hud.RowAt(0)); Check(_client.Hud.Open && _client.Hud.Title == "Παρέα", "the row of friends opens"); yield return Picture("company"); _client.Hud.Close();
            var climb = Game.Place.Climbs.Where(c => c.Kind != "rope" && Game.Ground.There(c.Shift, c.Variant)).OrderByDescending(c => c.Head.y).First(); Me.body.At = climb.Head; yield return new WaitForSecondsRealtime(.6f); Check(_client.Offer?.Verb == "climb", $"the ladder offers {_client.Offer?.Verb}"); yield return Tap(_client.Touch.Spot("Use")); var y = Me.body.y; yield return Drag(1, left, left + Vector2.down * h * .08f, 1f); Check(Me.body.mode == Mode.Climb && y - Me.body.y > .8f, $"the left thumb climbs down, {y - Me.body.y:0.0} m"); yield return Picture("climbs");
        }

        // ---- the same hands as a person ----

        private static IEnumerator Press(float seconds, params Key[] keys) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); yield return new WaitForSecondsRealtime(seconds); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return new WaitForSecondsRealtime(.25f); }
        private IEnumerator Go(string spot) { _client.Speed = 8; var plan = _bot.Go(spot).GetEnumerator(); var over = false; _client.Puppet = () => { if (!over && plan.MoveNext()) return plan.Current; over = true; return new GorgeInput { yaw = Me.body.yaw }; }; var limit = Time.unscaledTime + 90f; while (!over && Time.unscaledTime < limit) yield return null; _client.Puppet = null; _client.Speed = 1; Check(over, "reaches " + spot); yield return new WaitForSecondsRealtime(.4f); }
        private IEnumerator Use(string spot, string verb) { yield return Go(spot); Check(_client.Offer?.Verb == verb, $"{spot} offers {_client.Offer?.Verb ?? "nothing"} {_client.Offer?.Why}: {_client.Hud.HintText}"); yield return Press(.08f, Key.E); }
        private IEnumerator Panel(string spot, string verb, string shot) { yield return Use(spot, verb); Check(_client.Hud.Open, spot + " opens its panel"); yield return Picture(shot); }
        private IEnumerator Shut() { yield return Press(.08f, Key.Escape); Check(!_client.Hud.Open && !_client.Hud.Reading && !_client.Paused, "Esc closes it"); }

        private IEnumerator Hands()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); // someone may be typing
            InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); yield return new WaitForSecondsRealtime(.5f); yield return Picture("wakes"); var yaw = _client.Yaw; InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(200f, 0f) }); yield return new WaitForSecondsRealtime(.3f); Check(_client.Yaw - yaw > 5f, "the mouse turns the view");
            yield return Go("well"); foreach (var (key, side) in new[] { (Key.W, 0f), (Key.S, 180f), (Key.A, -90f), (Key.D, 90f) }) { var from = Me.body.At; yield return Press(.5f, key); var gone = Me.body.At - from; var way = Mathf.Atan2(gone.x, gone.z) * Mathf.Rad2Deg; Check(new Vector2(gone.x, gone.z).magnitude > .4f && Mathf.Abs(Mathf.DeltaAngle(way, _client.Yaw + side)) < 40f, $"{key} walks, {new Vector2(gone.x, gone.z).magnitude:0.0} m"); }
            yield return Press(.1f, Key.V); Check(_client.Close_, "V looks through the eyes"); yield return new WaitForSecondsRealtime(.4f); yield return Picture("eyes"); yield return Press(.1f, Key.V); Check(!_client.Close_, "V goes back behind");
            yield return Use("soil1", "sow"); Check(State.beds[0].crop != null, "E sows"); yield return Use("well", "fill"); Check(Me.water == GorgeGame.CanHolds, "E fills the can"); yield return Use("soil1", "water"); Check(State.beds[0].wet, "E waters"); yield return Picture("sown");
            yield return Press(.1f, Key.Tab); Check(_client.Hud.Open, "Tab opens the basket"); yield return Picture("basket"); yield return Press(.1f, Key.Tab); Check(!_client.Hud.Open, "Tab closes it"); yield return Panel("chest", "chest", "chest"); yield return Shut(); yield return Panel("stove", "cook", "stove"); yield return Shut(); yield return Use("phone0", "answer"); yield return Picture("phone"); Check(!string.IsNullOrEmpty(_client.Hud.Line), "the telephone says something");
            yield return Panel("shop", "shop", "shop"); var coins = State.coins; _client.Hud.Press(_client.Hud.Rows - 2); yield return new WaitForSecondsRealtime(.3f); Check(State.coins != coins || coins < 5, $"a row of the shop does its work, {coins} to {State.coins} coins"); yield return Shut(); yield return Use("cafe", "buy"); Check(GorgeItems.Count(Me.basket, GorgeItems.Coffee) > 0 || State.coins < 9, "E buys a coffee"); yield return Use("basket", "read"); Check(_client.Hud.Reading, "a note opens"); yield return Picture("note"); yield return Press(.08f, Key.E); Check(!_client.Hud.Reading, "E folds it"); yield return Use("depot", "takeParcel"); Check(State.parcels.Any(p => p.by == _client.Link.Me), "E takes a parcel"); yield return Picture("depot");
            yield return Panel("lender", "pay", "lender"); yield return Shut(); yield return Panel("hoist1", "hoist", "hoist"); yield return Shut(); var climb = Game.Place.Climbs.First(c => c.Shift == null); yield return Press(.1f, Key.Escape); Check(_client.Paused, "Esc stops it"); var clock = State.clock; yield return Picture("pause"); yield return new WaitForSecondsRealtime(.6f); Check(State.clock == clock, "the day waits"); yield return Shut(); yield return new WaitForSecondsRealtime(.4f); Check(State.clock > clock, "the day goes on");
            State.coins = 900; GorgeItems.Add(State.chest, "pulley"); GorgeItems.Add(State.chest, "featherLeaf"); GorgeItems.Add(State.chest, "paintedWindow"); yield return Panel("bench", "bench", "bench"); for (var i = 0; i < GorgeGame.Works.Length; i++) { _client.Hud.Press(i); yield return new WaitForSecondsRealtime(.25f); } Check(GorgeGame.Works.All(w => Game.Built(w.Id)), "the bench builds all six"); yield return Picture("built"); yield return Shut(); yield return Go("bed"); yield return Picture("quilt"); yield return Go("stove"); yield return Picture("pot"); yield return Go("well"); yield return Picture("barrel"); yield return Go("hoist0"); yield return Picture("window");
            State.hunt.to = "houseA"; State.hunt.pay = 90; State.hunt.by = null; yield return Panel("fixer", "job", "job"); _client.Hud.Press(0); yield return new WaitForSecondsRealtime(.4f); Check(State.hunt.by == _client.Link.Me && GorgeItems.Count(Me.basket, GorgeItems.Box) == 1, "the box is on the back"); yield return Picture("box"); State.hunt.wait = 0f; yield return Go("hoist1"); Me.body.At = new P3(-15.5f, -34f, 7.2f); var late = Time.unscaledTime + 12f; while (!State.hunt.on && Time.unscaledTime < late) yield return null; Check(State.hunt.on, "somebody walks behind"); var h = State.hunt; _client.Yaw = Mathf.Atan2(h.at.x - Me.body.x, h.at.z - Me.body.z) * Mathf.Rad2Deg - 14f; yield return new WaitForSecondsRealtime(.5f); var stood = h.at; yield return new WaitForSecondsRealtime(2f); Check(h.on && (h.at - stood).Length < .01f, "he stands while one looks"); Check(Vector3.Dot(Quaternion.Euler(0f, h.yaw, 0f) * Vector3.forward, new Vector3(Me.body.x - h.at.x, 0f, Me.body.z - h.at.z).normalized) > .98f, "his face is to the carrier"); { var seen = Camera.allCameras[0].WorldToScreenPoint(new Vector3(h.at.x, h.at.y + 1.6f, h.at.z)); Debug.Log($"[Gorge] he stands at {seen.x / Screen.width:0.000} {1f - seen.y / Screen.height:0.000} of the picture, {seen.z:0.0} m away"); } yield return Picture("behind"); var had = State.coins; _client.Yaw += 180f; late = Time.unscaledTime + 15f; while (h.by != null && Time.unscaledTime < late) yield return null; Check(h.by == null && State.coins == had - GorgeGame.Fine, "he takes the box when nobody looks"); yield return new WaitForSecondsRealtime(.4f); yield return Picture("caught");
            State.clock = 480f; yield return Use("lever3", "lever"); Check(State.Has("on." + Game.Place.Spot("lever3").Data), "E pulls the lever of the forest"); yield return Picture("lever"); var moon = Game.Place.Car("moon"); Me.body.At = moon.Stops[0]; yield return new WaitForSecondsRealtime(.6f); Check(_client.Offer?.Verb == "ride" && _client.Offer.Why == "no.still.moon", "the moon does not come down by day"); yield return Press(.08f, Key.E); yield return Picture("moon"); Check(Me.body.mode == Mode.Walk, "and nobody rides it");
            State.Flag("on.moon"); State.clock = 480f; yield return new WaitForSecondsRealtime(.3f); yield return Press(.08f, Key.E); Check(Me.body.mode == Mode.Ride, "E rides the moon"); yield return new WaitForSecondsRealtime(2.5f); yield return Picture("moonride"); var end = Time.unscaledTime + 60f; while (Me.body.mode == Mode.Ride && Time.unscaledTime < end) yield return null; Check(GorgePlace.LayerAt(Me.body.y) == 5, "down to the sea"); yield return Use("bell", "lever"); Check(State.Has("rung") && !Game.Open("boat3"), "the bell is rung and no boat has come yet"); yield return Picture("bell");
            State.Flag("on.boat3"); State.clock = 480f; yield return new WaitForSecondsRealtime(.3f); yield return Panel("theRope", "rope", "rope"); _client.Hud.Press(0); yield return new WaitForSecondsRealtime(3f); Check(Game.Ending == GorgeGame.Tug && _client.Hud.Reading, "the rope ends it, " + Game.Ending); yield return Picture("ending"); yield return Press(.08f, Key.E); Check(!_client.Hud.Reading, "E folds the ending"); yield return new WaitForSecondsRealtime(2.5f); yield return Picture("after");
            var save = GorgeClient.Arg("-gorgeSave"); _client.Link.Close(); if (save != null) Check(File.Exists(save), "the farm is on the disk");
        }
    }
}
