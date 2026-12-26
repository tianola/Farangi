using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The hand that holds a tool up while somebody is near enough to be struck: the left button and the mouse, the right trigger and its stick,
    /// or a thumb that drags from the button. A short press without a stroke is a plain blow at the moment of the press.
    /// With Press one press makes the whole stroke, towards where the eyes are.
    /// </summary>
    internal sealed class GorgeSwingHand
    {
        private enum By { None, Mouse, Pad, Touch }
        private const float Near = 9f, NearPad = 3.6f, Faces = 4.5f, Tap = .22f, Still = .2f, Begins = .15f;
        private By _by; private Vector2 _hand, _sent; private Vector2 _back; private float _since, _far, _at; private bool _tap, _drawn;
        /// <summary>Two choices of the menu: a press instead of a movement, and more time around a beat.</summary>
        public static bool Press { get => PlayerPrefs.GetInt("gorge.press", 0) != 0; set => PlayerPrefs.SetInt("gorge.press", value ? 1 : 0); }
        public static bool Wide { get => PlayerPrefs.GetInt("gorge.wide", 0) != 0; set => PlayerPrefs.SetInt("gorge.wide", value ? 1 : 0); }
        private string _way; private bool _pressed;
        public bool Up => _by != By.None || _way != null;
        public bool Pad { get; private set; }
        /// <summary>Whether a stroke has landed since the game began. Until then the screen says how it is done.</summary>
        public bool Knows { get; private set; }

        public static FoeState Closest(GorgeGame game, string key, Body b, float within)
        {
            FoeState best = null; foreach (var f in game.State.foes) { if (f.act == "gone" || f.act == "leave" || f.ghost && f.of != key) continue; var far = (f.at - b.At).Length; if (far < within) { within = far; best = f; } } return best;
        }

        /// <summary>Takes what the hand does out of the input, so that the view does not turn with it, and gives back what was not meant for a tool.</summary>
        public void Read(ref GorgeHands now, GorgeGame game, string key, Body b, bool offered, bool busy, ref float yaw, float pitch, float step)
        {
            if (GorgeKeys.PadUpdated) Pad = true; else if (now.Click || now.Grasp) Pad = false;
            var foe = busy || GorgeHand.Held(b) != null || b.mode != Mode.Walk && b.mode != Mode.Air ? null : Closest(game, key, b, Near); var far = foe == null ? Near : (foe.at - b.At).Length;
            var by = foe == null ? By.None : now.Swings ? By.Touch : now.Raise ? By.None : now.Trigger && far < (_by == By.Pad ? NearPad * 1.7f : NearPad) ? By.Pad : now.Grasp && (_by == By.Mouse || now.Click && !offered) ? By.Mouse : By.None;
            now.Run |= now.Trigger && by != By.Pad; now.Use |= now.Click && by != By.Mouse; if (busy) _tap = false;
            if (Press)
            {
                Knows |= b.holds && b.swing > 0f; var down = by != By.None; if (down && !_pressed && _way == null && b.swing <= 0f) { _way = GorgeStroke.Toward(Mathf.DeltaAngle(Mathf.Atan2(foe.at.x - b.x, foe.at.z - b.z) * Mathf.Rad2Deg, yaw), pitch); _since = 0f; _at = game.State.clock; } _pressed = down; by = By.None;
            }
            if (by != _by) { if (by != By.None) { _hand = _sent = Vector2.zero; _since = _far = 0f; _at = game.State.clock; _drawn = by != By.Touch; } else if (foe != null && !now.Raise && _since < Tap && _far < Still) _tap = true; _by = by; }
            if (by == By.None) return; _since += step; Knows |= b.holds && b.swing > 0f;
            _hand = by == By.Mouse ? Vector2.ClampMagnitude(_hand + now.Look * GorgeClient.HandPace, 1f) : Vector2.ClampMagnitude(by == By.Pad ? now.Right : now.SwingTo, 1f); _far = Mathf.Max(_far, _hand.magnitude);
            if (by == By.Touch)
            {
                // A thumb only drags one way, so the tool starts drawn back on the other side of the drag. Up starts just under the middle and pushes away.
                if (!_drawn && _hand.magnitude > Begins) { _drawn = true; var way = _hand.normalized; _back = way * (way.y > Mathf.Abs(way.x) ? -.32f : -.9f); _sent = _back; }
                _hand = _back * (1f - _far) + _hand;
            }
            if (by != By.Touch) now.Look = Vector2.zero; if (far < Faces && far > .3f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(foe.at.x - b.x, foe.at.z - b.z) * Mathf.Rad2Deg, 140f * step);
        }

        /// <summary>One tick. A slow frame spreads the stroke across the ticks it owes.</summary>
        public void Fill(ref GorgeInput input, float clock, ref int due)
        {
            if (_way != null) { if (!GorgeStroke.Hand(_way, _since, out input.hx, out input.hy)) { _way = null; input.hx = input.hy = 0f; return; } _since += GorgeGame.Tick; input.holds = true; input.strike = false; input.at = _at; return; }
            if (_tap) { _tap = false; input.strike = true; input.at = _at; return; } if (!Up || !_drawn) return;
            _sent = Vector2.Lerp(_sent, _hand, 1f / Mathf.Max(1, due)); due = Mathf.Max(1, due - 1); input.holds = true; input.strike = false; input.hx = _sent.x; input.hy = _sent.y; input.at = clock + GorgeGame.Tick;
        }
    }
}
