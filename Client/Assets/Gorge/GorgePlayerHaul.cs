using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StorybookFarm.Gorge
{
    /// <summary>-gorgeHaul: the rope of the nook is climbed with the keys and hand over hand with the mouse, swung on and leapt from, and lets go of a tired hand. Then a wall ladder up, and down with the feet outside.</summary>
    public sealed partial class GorgePlayer
    {
        private IEnumerator Hauls()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var real in InputSystem.devices.ToArray()) InputSystem.DisableDevice(real); InputSystem.AddDevice<Keyboard>().MakeCurrent(); InputSystem.AddDevice<Mouse>().MakeCurrent(); State.clock = 480f; State.finds.Clear();
            var rope = Game.Place.Climb("rope1"); var b = Me.body;

            // With a direction alone the hands take turns.
            yield return Hang(rope, .02f, 235f); Check((_client.Hud.HintText ?? "").Contains("κουνηθείς"), "says how: " + _client.Hud.HintText); yield return Picture("rope-foot");
            var from = b.along; Keys(Key.W); for (var i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(.4f); yield return Picture("rope-up"); } Keys(); Check(b.mode == Mode.Climb && b.along > from + .8f, $"W climbs {b.along - from:0.0} m"); yield return new WaitForSecondsRealtime(.6f); Check(b.gr == 1 && b.gl == 1, "both hands hold at rest"); yield return Picture("rope-rest");

            // The mouse pulls, hand over hand.
            from = b.along; var breath = b.breath; var began = Time.unscaledTime; yield return Pulls(6, .55f, true); Check(b.mode == Mode.Climb && b.along > from + 1.2f, $"six pulls of the mouse win {b.along - from:0.0} m in {Time.unscaledTime - began:0.0} s for {breath - b.breath:0} breath, rhythm {b.tact:0.0}");

            // Swinging, and off with the swing.
            yield return Hang(rope, 4f, 270f); began = Time.unscaledTime; var most = 0f; var shot = 0; var side = 1; while (Time.unscaledTime - began < 14f && b.mode == Mode.Climb)
            {
                var v = b.vz; if (Mathf.Abs(v) > .05f) side = v > 0f ? 1 : -1; Keys(side > 0 ? Key.D : Key.A); most = Mathf.Max(most, Mathf.Abs(b.sz)); if (shot < 4 && Mathf.Abs(b.sz) > .35f + shot * .4f) { shot++; yield return Picture("swing"); } if (most > 1.7f && Mathf.Abs(b.sz) < .25f && Mathf.Abs(b.vz) > 1.5f) break; yield return null;
            }
            Check(most > 1.5f, $"the weight swings the rope {most:0.0} m out"); var at = b.At; Keys(side > 0 ? Key.D : Key.A, Key.Space); yield return new WaitForSecondsRealtime(.25f); yield return Picture("off-the-swing"); Keys(); began = Time.unscaledTime; while (Time.unscaledTime - began < 4f && b.mode != Mode.Walk) yield return null; var far = P3.Flat(at, b.At); Check(b.mode == Mode.Walk && far > 2f, $"lands {far:0.0} m away, {b.mode} at {b.At}"); yield return Picture("landed-and-the-rope-swings-on");

            // Both hands open.
            yield return Hang(rope, 6f, 235f); yield return Hold_(true, false, 0f, .4f); Mouse_(false, false, 0f); from = b.along; Me.body.breath = 0f; yield return new WaitForSecondsRealtime(.35f); Keys(Key.W); yield return new WaitForSecondsRealtime(.3f); yield return Picture("slips"); Keys(); Check(b.slipping || b.along < from - .5f, $"without breath the hands slide, {from - b.along:0.0} m"); b.breath = 60f; yield return Hold_(true, true, 0f, .4f); Check(b.mode == Mode.Walk || !b.slipping, "closing the hands stops it"); yield return Picture("caught-again"); Mouse_(false, false, 0f);

            // The rope of a friend, from above.
            GorgeAir.Rest(b); b.mode = Mode.Walk; b.on = null; b.gr = b.gl = 0; yield return Put(rope.Head, 90f); Check(b.mode == Mode.Walk, "stands above the rope, " + b.mode); _client.Yaw = 60f; _client.Pitch = 18f; Act_("holdRope", rope.Id); yield return new WaitForSecondsRealtime(.6f); Check(Me.holding == rope.Id && (_client.Hud.HintText ?? "").Contains("τεντώσεις"), "holds the rope from above: " + _client.Hud.HintText); yield return Picture("holds-slack"); yield return Hold_(false, true, 0f, .6f); Check(b.gr == 1, "the button pulls it taut"); yield return Picture("holds-taut"); Mouse_(false, false, 0f); yield return new WaitForSecondsRealtime(.3f); Check(b.gr == 0 && Me.holding == rope.Id, "without it the rope is slack and still held"); Act_("holdRope", rope.Id);

            // A wall ladder.
            var wall = Game.Place.Climb("ladderG1"); yield return Hang(wall, .02f, 40f); yield return Picture("ladder-foot"); from = b.along; Keys(Key.W); for (var i = 0; i < 3; i++) { yield return new WaitForSecondsRealtime(.35f); yield return Picture("ladder-up"); } Keys(); Check(b.along > from + .8f, $"W climbs the ladder {b.along - from:0.0} m"); yield return Pulls(4, .5f, false); yield return Picture("ladder-by-hand");
            yield return Hang(wall, 9f, 40f); began = Time.unscaledTime; Keys(Key.S, Key.LeftShift); yield return new WaitForSecondsRealtime(.6f); yield return Picture("ladder-slide"); while (Time.unscaledTime - began < 8f && b.mode == Mode.Climb) yield return null; Keys(); Check(b.mode == Mode.Walk && Time.unscaledTime - began < 5f, $"slides down nine metres in {Time.unscaledTime - began:0.0} s, {b.mode}");

            // The lift behind the stage: a bag on the other end of its rope, and the hands.
            var lift = Game.Place.Car(StageLevel.Lift); var line = Game.GripOf(StageLevel.Line); yield return Put(lift.Stops[1], 0f); began = Time.unscaledTime; while (Time.unscaledTime - began < 25f && Game.Turned(StageLevel.Line) < 1f) yield return null; Check(Game.Turned(StageLevel.Line) >= 1f, "the empty lift waits above"); yield return Put(Game.Place.Spot("bags").At, 60f); yield return Picture("bags"); Check(_client.Offer?.Verb == "unbag", "the bags offer " + _client.Offer?.Verb);
            yield return Put(lift.Stops[1], 0f); _client.Yaw = 30f; yield return Offered("ride", "lift-above"); yield return new WaitForSecondsRealtime(.4f); Check(b.mode == Mode.Ride, "steps in, " + b.mode); _client.Yaw = 40f; Act_("grip", StageLevel.Line); yield return new WaitForSecondsRealtime(.5f); Check(b.mode == Mode.Grip, "takes the rope, " + b.mode); Check((_client.Hud.HintText ?? "").Contains("σκοινί"), "says how: " + _client.Hud.HintText); yield return Picture("lift-rope");
            began = Time.unscaledTime; Keys(Key.S); yield return new WaitForSecondsRealtime(4f); yield return Picture("lift-down"); while (Time.unscaledTime - began < 40f && Game.Turned(StageLevel.Line) > 0f) yield return null; Keys(); Check(Game.Turned(StageLevel.Line) <= 0f, $"S lets it down in {Time.unscaledTime - began:0} s"); yield return Picture("lift-below"); b.breath = 100f;
            began = Time.unscaledTime; Keys(Key.LeftShift); yield return new WaitForSecondsRealtime(5f); yield return Picture("lift-up"); while (Time.unscaledTime - began < 60f && b.mode == Mode.Grip && Game.Turned(StageLevel.Line) < 1f) yield return null; Keys(); Check(Game.Turned(StageLevel.Line) >= 1f, $"the hands pull it up in {Time.unscaledTime - began:0} s, breath {b.breath:0}, {b.mode}"); yield return new WaitForSecondsRealtime(.3f);

            // Without the bag, and nobody holds it.
            if (b.mode == Mode.Grip) Act_("letGo", null); yield return new WaitForSecondsRealtime(.3f); yield return Put(lift.Stops[1], 0f); Act_("ride", lift.Id); State.Flag(StageLevel.Bare); began = Time.unscaledTime; yield return new WaitForSecondsRealtime(2.5f); yield return Picture("lift-falls"); while (Time.unscaledTime - began < 20f && Game.Turned(StageLevel.Line) > 0f) yield return null; Check(b.dazed > 0f || b.breath < 98f, $"falls ten metres in {Time.unscaledTime - began:0.0} s and throws one to their knees, breath {b.breath:0}"); yield return Picture("lift-thrown");
            yield return Put(Game.Place.Spot("bags").At, 60f); yield return Offered("bag", "bags-below"); yield return new WaitForSecondsRealtime(4f); yield return Picture("bag-goes-down");
        }

        private void Act_(string verb, string target) => _client.Link.Do(new GorgeAct { verb = verb, target = target }, _ => { });

        private IEnumerator Hang(Climb c, float along, float eyes)
        {
            Mouse_(false, false, 0f); yield return Put(c.Foot, _client.Yaw); if (!Game.Ground.There(c.Shift, c.Variant)) { Check(false, c.Id + " is not there"); yield break; } var b = Me.body; GorgeAir.Rest(b); b.mode = Mode.Walk; b.At = c.Foot; Check(GorgeWalk.Hold(Game.Ground, b, c), "takes hold of " + c.Id); b.along = along; b.breath = 100f; b.yaw = Mathf.Atan2(c.Head.x - c.Foot.x, c.Head.z - c.Foot.z) * Mathf.Rad2Deg; _client.Yaw = eyes; _client.Pitch = -4f; yield return new WaitForSecondsRealtime(1f);
        }

        private static void Mouse_(bool left, bool right, float up) { var m = new MouseState { delta = new Vector2(0f, up) }; if (left) m = m.WithButton(MouseButton.Left); if (right) m = m.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(Mouse.current, m); }
        private static IEnumerator Hold_(bool left, bool right, float speed, float seconds) { var began = Time.unscaledTime; while (Time.unscaledTime - began < seconds) { Mouse_(left, right, speed * Time.unscaledDeltaTime); yield return null; } }

        // The right hand first, so the mouse goes down for it and up for the left one.
        private IEnumerator Pulls(int count, float seconds, bool pictures) { for (var i = 0; i < count; i++) { var right = i % 2 == 0; yield return Hold_(!right, right, (right ? -1f : 1f) * 260f / seconds, seconds * .5f); if (pictures && i < 4) yield return Picture("rope-by-hand"); yield return Hold_(!right, right, (right ? -1f : 1f) * 260f / seconds, seconds * .5f); } Mouse_(false, false, 0f); yield return null; }
    }
}
