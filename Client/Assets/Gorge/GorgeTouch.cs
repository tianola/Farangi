using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// Playing with thumbs. The left half of the glass is a stick that appears where the thumb lands, the right half turns the view,
    /// and the one large button says what it will do. It shows itself at the first touch and leaves when a key or a mouse is used.
    /// </summary>
    public sealed class GorgeTouch : MonoBehaviour
    {
        private const float Throw = 95f, RunAt = .92f, Turn = .16f;
        private sealed class Knob { public string Name; public RectTransform Place; public Text Words; public Image Face; public bool Down, Pressed, Stays, On; public CanvasGroup Group; }
        private GorgeHud _hud; private RectTransform _all, _ring, _thumb; private Knob _use, _run, _lamp, _bag, _menu, _leap, _call, _hit; private readonly List<Knob> _knobs = new List<Knob>(); private readonly Dictionary<int, Knob> _held = new Dictionary<int, Knob>(); private int _stick, _look; private Vector2 _from, _move, _turn; private Sprite _round; private float _pixel = 1f;
        private Knob _glance; private Vector2 _drag, _dragFrom;
        private string _on;
        private HandTouch _leftHand, _rightHand;

        private struct HandTouch
        {
            public int Id;
            public Vector2 Origin, Start, Target;
        }
        /// <summary>Where a finger touched the view for a moment without turning it.</summary>
        public Vector2? Tap { get; private set; } private float _since, _went;
        public bool Drawn => On && _all.gameObject.activeInHierarchy && _all.GetComponentInParent<Canvas>() != null;
        public string Leap { set { if (_leap.Words.text != value) _leap.Words.text = value; } }
        /// <summary>Whether somebody is near enough to be struck. Without them the button is not there.</summary>
        public string Hit { set { if (_hit.Words.text != value) _hit.Words.text = value; } }
        public bool Fight { set => _hit.Group.alpha = value ? 1f : 0f; }
        public bool On { get; private set; } public string Offer { set { _use.Group.alpha = value == null ? 0f : 1f; if (value != null && _use.Words.text != value) _use.Words.text = value; } }

        public void Begin(GorgeHud hud)
        {
            _hud = hud; _round = Round(); _all = new GameObject("Thumbs", typeof(RectTransform)).GetComponent<RectTransform>(); _all.SetParent(hud.Root, false); _all.anchorMin = Vector2.zero; _all.anchorMax = Vector2.one; _all.offsetMin = _all.offsetMax = Vector2.zero; _all.SetAsFirstSibling();
            _ring = Disc("Stick", _all, new Color(.9f, .93f, .84f, .16f), 230f); _thumb = Disc("Thumb", _ring, new Color(.9f, .93f, .84f, .5f), 96f); _ring.anchorMin = _ring.anchorMax = Vector2.zero; Rest();
            _use = Button("Use", new Vector2(-64f, 250f), new Vector2(430f, 128f), 34, false); _lamp = Button("Λάμπα", new Vector2(-64f, 92f), new Vector2(200f, 120f), 28, true); _run = Button("Τρέξε", new Vector2(-294f, 92f), new Vector2(200f, 120f), 28, true); _leap = Button("Πήδα", new Vector2(-524f, 92f), new Vector2(200f, 120f), 28, false); _call = Button("Σφύρα", new Vector2(-524f, 250f), new Vector2(200f, 128f), 28, false); _hit = Button("Χτύπα", new Vector2(-64f, 398f), new Vector2(200f, 128f), 28, false); Fight = false; _bag = Button("Καλάθι", new Vector2(-64f, -52f), new Vector2(190f, 96f), 28, false, true); _menu = Button("Μενού", new Vector2(-274f, -52f), new Vector2(190f, 96f), 28, false, true); Offer = null; Show(Application.isMobilePlatform || GorgeClient.Has("-gorgeTouch"));
            _glance = Button("Κοίτα", new Vector2(-484f, -52f), new Vector2(190f, 96f), 28, false, true);
            _glance.Group.alpha = 0f;
        }

        private static Sprite Round()
        {
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[n * n]; for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { var far = new Vector2(x + .5f - n / 2f, y + .5f - n / 2f).magnitude; c[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(n / 2f - far))); }
            t.SetPixels32(c); t.Apply(false, true); return Sprite.Create(t, new Rect(0f, 0f, n, n), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(60f, 60f, 60f, 60f));
        }
        private RectTransform Disc(string name, RectTransform under, Color colour, float size) { var i = GorgeHud.Box(name, under, colour); i.sprite = _round; i.rectTransform.sizeDelta = new Vector2(size, size); return i.rectTransform; }

        private Knob Button(string name, Vector2 at, Vector2 size, int points, bool stays, bool top = false)
        {
            var corner = new Vector2(1f, top ? 1f : 0f); var i = GorgeHud.Box(name, _all, new Color(.03f, .08f, .09f, .72f)); i.sprite = _round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 128f / size.y; var r = i.rectTransform; r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; r.sizeDelta = size;
            var k = new Knob { Name = name, Place = r, Face = i, Stays = stays, Words = _hud.Words("Words", r, new Vector2(.5f, .5f), Vector2.zero, size - new Vector2(28f, 12f), points, TextAnchor.MiddleCenter, new Color(.94f, .93f, .84f), false), Group = i.gameObject.AddComponent<CanvasGroup>() }; k.Words.text = name; k.Words.resizeTextForBestFit = true; k.Words.resizeTextMinSize = 20; k.Words.resizeTextMaxSize = points; k.Words.verticalOverflow = VerticalWrapMode.Truncate; _knobs.Add(k); return k;
        }

        /// <summary>Where a button is on the glass. For checks.</summary>
        public Vector2 Spot(string name) { foreach (var k in _knobs) if (k.Name == name) { var c = new Vector3[4]; k.Place.GetWorldCorners(c); return (c[0] + c[2]) * .5f; } return Vector2.zero; }

        public bool Shows(string name) { foreach (var k in _knobs) if (k.Name == name) return k.Group.alpha > .5f; return false; }

        private void Show(bool on) { On = on; _all.gameObject.SetActive(on); if (!on) Let(); }
        private void Let() { _held.Clear(); _stick = _look = 0; _move = _turn = Vector2.zero; _leftHand = _rightHand = default; foreach (var k in _knobs) { k.Down = k.Pressed = false; if (k.Stays) k.On = false; } Rest(); }
        private void Rest() { _ring.anchoredPosition = new Vector2(230f, 230f); _thumb.anchoredPosition = Vector2.zero; }

        /// <summary>Reads the glass and adds to what the keys said.</summary>
        internal bool Holds;
        public void Read(ref GorgeHands hands, float sensitivity, Body body)
        {
            var glass = Touchscreen.current; var touched = glass != null && glass.primaryTouch.press.isPressed; if (!On && touched) Show(true); else if (On && !touched && !Application.isMobilePlatform && !GorgeClient.Has("-gorgeTouch") && (hands.Move.sqrMagnitude > .1f || hands.Use || hands.Menu)) Show(false); if (!On || glass == null) return;
            var on = body.mode == Mode.Crag ? null : GorgeHand.Held(body); Tap = null; // on a rock the stick shows the way and a hold is touched
            if (on != _on) { _on = on; Let(); }
            _glance.Group.alpha = on != null ? 1f : 0f;
            var busy = _hud.Open || _hud.Reading; _all.gameObject.SetActive(!busy); foreach (var k in _knobs) k.Pressed = false; _turn = Vector2.zero;
            if (busy) { Let(); if (_hud.Reading && glass.primaryTouch.press.wasPressedThisFrame) hands.Use = true; return; } // a note is folded by touching it anywhere
            _pixel = Mathf.Max(.01f, _all.lossyScale.x); foreach (var t in glass.touches) Finger(t.ReadValue(), body);
            hands.Move = _stick != 0 ? _move : hands.Move; hands.Run |= _run.On || _stick != 0 && _move.magnitude > RunAt; hands.Raise |= _lamp.On; hands.Use |= _use.Pressed && _use.Group.alpha > .5f; hands.Jump |= _leap.Pressed && !Holds; hands.CloseRight |= Holds && _leap.Down; hands.Whistle |= _call.Pressed; hands.Swings = _hit.Down; hands.SwingTo = _drag; hands.Bag |= _bag.Pressed; hands.Menu |= _menu.Pressed; hands.Look += _turn * (Turn * sensitivity);
            if (on != null && (_leftHand.Id != 0 || _rightHand.Id != 0 || touched || hands.GripDevice == GripDevice.Touch))
            {
                hands.GripDevice = GripDevice.Touch;
                hands.CloseLeft = _leftHand.Id != 0;
                hands.CloseRight = _rightHand.Id != 0;
                hands.LeftTarget = _leftHand.Target;
                hands.RightTarget = _rightHand.Target;
                if (_glance.Down)
                {
                    hands.Glance += _turn * (Turn * sensitivity);
                    hands.FreeLook = true;
                }
            }
            foreach (var k in _knobs) k.Face.color = k.Down || k.On ? new Color(.17f, .32f, .32f, .9f) : new Color(.03f, .08f, .09f, .72f);
        }

        private void Finger(TouchState t, Body body)
        {
            var id = t.touchId; if (id == 0) return; var at = t.position; var phase = t.phase;
            if (_on != null) { GripFinger(t, body); return; }
            if (phase == UnityEngine.InputSystem.TouchPhase.Began && !_held.ContainsKey(id) && id != _stick && id != _look)
            {
                foreach (var k in _knobs) if (k.Group.alpha > .5f && RectTransformUtility.RectangleContainsScreenPoint(k.Place, at, null)) { _held[id] = k; k.Down = k.Pressed = true; if (k.Stays) k.On = !k.On; if (k == _hit) { _dragFrom = at; _drag = Vector2.zero; } return; }
                if (at.x < Screen.width * .45f) { if (_stick != 0) return; _stick = id; _from = at; _move = Vector2.zero; _ring.position = at; _thumb.anchoredPosition = Vector2.zero; } else if (_look == 0) { _look = id; _since = Time.unscaledTime; _went = 0f; } return;
            }
            var over = phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled;
            if (_held.TryGetValue(id, out var held)) { if (over) { held.Down = false; _held.Remove(id); } else if (held == _hit) _drag = Vector2.ClampMagnitude((at - _dragFrom) / (Throw * _pixel), 1f); return; }
            if (id == _stick) { if (over) { _stick = 0; _move = Vector2.zero; Rest(); return; } var d = (at - _from) / _pixel; var far = d.magnitude; if (far > Throw * 1.5f) { _from = at - d.normalized * (Throw * 1.5f * _pixel); _ring.position = _from; d = d.normalized * Throw; } d = Vector2.ClampMagnitude(d, Throw); _thumb.anchoredPosition = d; _move = d.magnitude < 12f ? Vector2.zero : d / Throw; }
            else if (id == _look) { if (over) { _look = 0; if (_went < 14f && Time.unscaledTime - _since < .35f) Tap = at; return; } _went += t.delta.magnitude / _pixel; _turn += t.delta / _pixel; }
        }

        private void GripFinger(TouchState touch, Body body)
        {
            var id = touch.touchId;
            var at = touch.position;
            bool began = touch.phase == UnityEngine.InputSystem.TouchPhase.Began;
            bool over = touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled;
            if (_held.TryGetValue(id, out var held))
            {
                if (over) { held.Down = false; _held.Remove(id); }
                return;
            }

            if (id == _leftHand.Id) MoveHand(ref _leftHand, touch, over, false);
            else if (id == _rightHand.Id) MoveHand(ref _rightHand, touch, over, _glance.Down);
            else if (began)
            {
                foreach (var knob in _knobs)
                {
                    if (knob.Group.alpha <= .5f || !RectTransformUtility.RectangleContainsScreenPoint(knob.Place, at, null)) continue;
                    _held[id] = knob;
                    knob.Down = knob.Pressed = true;
                    if (knob.Stays) knob.On = !knob.On;
                    return;
                }
                if (at.x < Screen.width * .5f)
                {
                    if (_leftHand.Id == 0) StartHand(ref _leftHand, id, at, new Vector2(body.lx, body.ly));
                }
                else if (_rightHand.Id == 0) StartHand(ref _rightHand, id, at, new Vector2(body.hx, body.hy));
            }
        }

        private static void StartHand(ref HandTouch hand, int id, Vector2 at, Vector2 start)
        {
            hand = new HandTouch { Id = id, Origin = at, Start = start, Target = start };
        }

        private void MoveHand(ref HandTouch hand, TouchState touch, bool over, bool glance)
        {
            if (over) { hand.Id = 0; return; }
            if (glance)
            {
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved) _turn += touch.delta / _pixel;
                hand.Origin = touch.position;
                hand.Start = hand.Target;
            }
            else hand.Target = Vector2.ClampMagnitude(hand.Start + (touch.position - hand.Origin) / (Throw * _pixel), 1f);
        }
    }
}
