using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    /// <summary>Hands and eyes: it turns keys into inputs, shows what the rules answer and never decides anything itself.</summary>
    public sealed class GorgeClient : MonoBehaviour
    {
        public GorgeLook Look; public GorgeHud Hud; public Font Font;
        public IGorgeLink Link { get; private set; } public Func<GorgeHands> Source; public Func<GorgeInput?> Puppet; public float Yaw, Pitch = 8f; public int Speed = 1; public bool Close_ { get; private set; } public GorgeOffer Offer { get; private set; }
        private float _rest, _distance = 3.2f, _sensitivity, _dark = 1f, _aside = .42f; private Vector3 _eye; private int _seq, _day; private GorgeHands _now; private bool _paused, _leap, _strike, _pressed; private Vector2 _hand; private string _held; private string _open; private GorgeAlone _home; private GorgeTouch _touch; public GorgeTouch Touch => _touch; private GorgeTogether _calling; private readonly List<(Vector2, string, float)> _friends = new List<(Vector2, string, float)>();
        private GorgeGame Game => Link.Game; private PlayerState Me => Game.Find(Link.Me); public bool Paused => _paused;
        private readonly Body _preview = new Body();
        private readonly GorgeKeys _keys = new GorgeKeys();

        public static string Arg(string name) { var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private void Awake()
        {
            QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; _sensitivity = PlayerPrefs.GetFloat("gorge.look", 1f); AudioListener.volume = PlayerPrefs.GetFloat("gorge.sound", .8f); Close_ = PlayerPrefs.GetInt("gorge.eyes", 0) == 1;
            _touch = gameObject.AddComponent<GorgeTouch>(); Look.Begin(); Go(_home = new GorgeAlone(Arg("-gorgeSave") ?? Path.Combine(Application.persistentDataPath, "gorge", "farm.json"), "Εσύ")); if (Source == null) Source = Read; if (!Application.isEditor) StartCoroutine(Fill());
        }

        // From here on the screen shows this farm.
        private void Go(IGorgeLink link)
        {
            Link = link; _line = default; _offered = null; _held = null; _keys.Reset(); Look.Use(Game, link.Me); var b = Me.body; Yaw = b.yaw; _eye = new Vector3(b.x, b.y + 1.25f, b.z); _day = Game.State.day; _rest = 0f; _dark = 1f; Offer = null;
        }

        /// <summary>Calls a shared farm. An empty code founds a new one. The own farm waits, saved.</summary>
        public bool Call(string where, string farm, string name)
        {
            var at = GorgeTogether.Address(where); if (at == null) { Hud.Say("Αυτή η διεύθυνση δεν είναι σωστή. Έξω από τον υπολογιστή σου πρέπει να αρχίζει με wss://.", 6f); return false; } if (string.IsNullOrWhiteSpace(name)) { Hud.Say(GorgeText.Of("no.name")); return false; } if (!string.IsNullOrWhiteSpace(farm) && GorgeWire.Code(farm) == null) { Hud.Say(GorgeText.Of("no.farm")); return false; }
            _calling?.Close(); _home.Save(); _calling = new GorgeTogether(at, string.IsNullOrWhiteSpace(farm) ? null : GorgeWire.Code(farm), Secret(), name.Trim()); Hud.Say("Συνδέομαι."); return true;
        }

        // What tells the host that it is the same person again. It never reaches the other players.
        private static string Secret()
        {
            var s = Arg("-gorgeSecret") ?? PlayerPrefs.GetString("gorge.secret", ""); if (s.Length >= 32) return s; var b = new byte[24]; using (var dice = System.Security.Cryptography.RandomNumberGenerator.Create()) dice.GetBytes(b); s = Convert.ToBase64String(b); PlayerPrefs.SetString("gorge.secret", s); PlayerPrefs.Save(); return s;
        }

        private void Lines()
        {
            var now = Time.unscaledTime; if (_calling != null)
            {
                _calling.Pump(now); if (_calling.Ready) { var t = _calling; _calling = null; if (Link is GorgeTogether old) old.Close(); Hud.Close(); Go(t); if (!Has("-gorgeFriend")) PlayerPrefs.SetString("gorge.farm", t.Farm); Hud.Say("Κωδικός της φάρμας: " + GorgeWire.Shown(t.Farm), 7f); } else if (_calling.Over) { Hud.Say(_calling.Trouble, 6f); _calling = null; }
            }
            if (!(Link is GorgeTogether with)) return; with.Pump(now); if (with.Broken && with.Trouble != null) Hud.Say(with.Trouble, 1.5f); if (with.Over) { Hud.Say(with.Trouble, 7f); Home(); }
        }

        private void Home() { if (Link is GorgeTogether t) t.Close(); Hud.Close(); Go(_home); }

        private void Start() { _touch.Begin(Hud); if (Link.Trouble != null) Hud.Say(Link.Trouble, 8f); if (Game.State.notes.Count == 0) Hud.Say("Χτυπάει το κόκκινο τηλέφωνο, στην άκρη του γκρεμού.", 7f); Hud.Hint(null); }

        private IEnumerator Fill()
        {
            if (!Has("-screen-width") && !Application.isMobilePlatform) { var main = Display.main; Screen.SetResolution(main.systemWidth, main.systemHeight, FullScreenMode.FullScreenWindow); yield return null; yield return null; }
            GorgeQuality.Apply(Look);
        }

        private bool Holds => Me.holding != null && Me.body.mode == Mode.Walk;
        private GorgeHands Read() { _touch.Holds = Holds; return _keys.Read(_touch, _sensitivity, Hud.Open || Hud.Reading, Me.body, Holds); }

        // ---- every frame ----

        private void Update()
        {
            Lines(); _now = Facing(Source()); if (Hud.Writing) _now = new GorgeHands { Menu = _now.Menu }; var step = Mathf.Min(.1f, Time.unscaledDeltaTime); var busy = Hud.Open || Hud.Reading; if (Puppet == null) _swing.Read(ref _now, Game, Link.Me, Me.body, _fight != null || Offer != null && GorgeSwingHand.Closest(Game, Link.Me, Me.body, 4f) == null, busy, ref Yaw, step); else _now.Use |= _now.Click;
            if (_now.Back && busy) Hud.Close(); else if (_now.Menu) { if (busy) Hud.Close(); else Pause(); } else if (_now.Bag) { if (busy) Hud.Close(); else Bag(); } else if (_now.Use) { if (Hud.Reading) Hud.Close(); else if (!busy) Use(); }
            if (!busy) Touches(); if (!busy && _now.Jump) _leap = true; if (!busy && _now.Strike) { if (Cabin != null) Act("gear"); else _strike = true; } if (!busy && _now.Whistle) Act("whistle");
            if (_now.Eye) { Close_ = !Close_; PlayerPrefs.SetInt("gorge.eyes", Close_ ? 1 : 0); } busy = Hud.Open || Hud.Reading; Cursor.lockState = busy || _touch.On ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = busy;
            if (!busy && Puppet == null && GorgeHand.Held(Me.body) != null && (Me.body.mode != Mode.Crag || _now.GripDevice != GripDevice.Legacy)) Pull(step); else if (!busy && Puppet == null && Hauls) Haul(step); else if (!busy && Puppet == null) { _held = null; if (Me.body.mode != Mode.Climb) _hauled = null; Yaw += _now.Look.x; Pitch = Mathf.Clamp(Pitch - _now.Look.y, -50f, 66f); }
            if (!_paused || !Link.Alone) { var speed = Link.Alone ? Speed : 1; _rest += step * speed; var most = speed * 4; var ticks = GorgeCost.Begin(); _due = Mathf.Clamp((int)(_rest / GorgeGame.Tick), 1, most); while (_rest >= GorgeGame.Tick && most-- > 0) { _rest -= GorgeGame.Tick; Tick(busy); } GorgeCost.End("ticks", ticks); if (most <= 0) _rest = 0f; }
            var shown = GorgeCost.Begin();
            var preview = Preview(busy);
            Look.Show(Link.Me, Mathf.Clamp01(_rest / GorgeGame.Tick), _paused && Link.Alone ? 0f : step, Yaw, Pitch, Lamp(busy), preview);
            GorgeCost.End("look", shown); shown = GorgeCost.Begin(); Eyes(step); Words(step); Friends(); GorgeCost.End("words", shown);
        }

        internal const float HandPace = .107f;
        private Vector2 _sent, _leftHand, _leftSent;
        private int _due = 1; private readonly GorgeSwingHand _swing = new GorgeSwingHand();
        private void Pull(float step)
        {
            var b = Me.body;
            if (_held != b.on)
            {
                _held = b.on;
                _hand = _sent = new Vector2(b.hx, b.hy);
                _leftHand = _leftSent = new Vector2(b.lx, b.ly);
            }
            if (_now.FreeLook)
            {
                Yaw += _now.Glance.x;
                Pitch = Mathf.Clamp(Pitch - _now.Glance.y, -50f, 66f);
            }
            else
            {
                var k = 1f - Mathf.Exp(-5f * step);
                var grip = Game.Place.Grip(b.on); var rows = grip?.Kind == Grip.Oar;
                if (b.mode == Mode.Crag) { if (b.gr > 0 && _now.CloseRight) _hand = _sent = new Vector2(b.hx, b.hy); if (b.gl > 0 && _now.CloseLeft) _leftHand = _leftSent = new Vector2(b.lx, b.ly); }
                Yaw = Mathf.LerpAngle(Yaw, (grip == null ? b.yaw : Game.GripYaw(grip)) - (Close_ ? 0f : rows ? 180f : 24f), k);
                Pitch = Mathf.Lerp(Pitch, Close_ || rows ? 16f : 12f, k);
            }

            switch (_now.GripDevice)
            {
                case GripDevice.Mouse:
                case GripDevice.Keys:
                    _leftHand = Vector2.ClampMagnitude(_leftHand + _now.HandDelta, 1f);
                    _hand = Vector2.ClampMagnitude(_hand + _now.HandDelta, 1f);
                    break;
                case GripDevice.Pad:
                    _leftHand = _now.LeftTarget;
                    if (!_now.FreeLook) _hand = _now.RightTarget;
                    break;
                case GripDevice.Touch:
                    if (_now.CloseLeft) _leftHand = _now.LeftTarget;
                    if (_now.CloseRight) _hand = _now.RightTarget;
                    break;
                default:
                    if (!_now.FreeLook) _hand = _now.Stick ? _now.Right : Vector2.ClampMagnitude(_hand + _now.Look * HandPace, 1f);
                    break;
            }
        }

        // Whoever rows looks back, but from behind the boat one looks where it goes: there the hand on the left of the screen holds the oar on the left.
        // With one oar only, either hand will do.
        private GorgeHands Facing(GorgeHands h)
        {
            if (Me?.body.mode != Mode.Grip || Game.Place.Grip(Me.body.on) is not { Kind: Grip.Oar } oar) return h;
            if (oar.Twin == null) { if (h.CloseLeft && !h.CloseRight) h.RightTarget = h.LeftTarget; h.CloseRight |= h.CloseLeft; h.CloseLeft = false; }
            else if (!Close_) { (h.CloseLeft, h.CloseRight) = (h.CloseRight, h.CloseLeft); (h.LeftTarget, h.RightTarget) = (h.RightTarget, h.LeftTarget); }
            return h;
        }

        // On a rope with a button held: whichever hand holds first is pulled down by the mouse going down, and the other one goes up. With the other button the mouse then pulls on its way up,
        // so it never has to be lifted. Whoever lets both go for a while starts anew with whichever hand they like.
        private bool Hauls => Me.body.mode == Mode.Climb && _now.GripDevice != GripDevice.Legacy; private string _hauled; private float _haul, _hauling, _hauledAt; private int _lead = 1; private const float Middle = .316f, Swing = .5f;
        private void Haul(float step)
        {
            var b = Me.body; if (_hauled != b.on || Time.unscaledTime - _hauledAt > .7f) { _hauled = b.on; _lead = _now.CloseLeft && !_now.CloseRight ? -1 : 1; _haul = _hauling = Mathf.Clamp((b.hy - b.ly) * .5f / Swing, -1f, 1f) * _lead; } _hauledAt = Time.unscaledTime;
            if (_now.FreeLook) { Yaw += _now.Glance.x; Pitch = Mathf.Clamp(Pitch - _now.Glance.y, -50f, 66f); } else _haul = Mathf.Clamp(_haul + _now.HandDelta.y * 1.6f, -1f, 1f);
        }
        private void Haul(ref GorgeInput input, bool busy)
        {
            _hauling = Mathf.Lerp(_hauling, _haul, 1f / _due); _due = Mathf.Max(1, _due - 1); var pad = _now.GripDevice == GripDevice.Pad; input.own = !busy; input.up = 0f; input.loosed = !_now.CloseRight; input.left = _now.CloseLeft;
            input.hx = .06f; input.lx = -.06f; input.hy = Middle + Swing * (pad ? _now.RightTarget.y : _hauling * _lead); input.ly = Middle + Swing * (pad ? _now.LeftTarget.y : -_hauling * _lead); if (pad) input.mx = input.mz = 0f;
        }

        // On a rock: with buttons the hands are moved one by one, with a direction alone, or a touched hold, they find their own way.
        private int _wanted; private float _wants;
        private void Cling(ref GorgeInput input, bool busy)
        {
            var b = Me.body; input.mx = input.mz = input.up = 0f; input.run = false; if (busy || Game.Place.Crag(b.on) is not { } rock) { _wanted = 0; return; }
            if (_now.GripDevice != GripDevice.Legacy)
            {
                _sent = Vector2.Lerp(_sent, _hand, 1f / _due); _leftSent = Vector2.Lerp(_leftSent, _leftHand, 1f / _due); _due = Mathf.Max(1, _due - 1); input.own = true; input.loosed = !_now.CloseRight; input.left = _now.CloseLeft; input.hx = _sent.x; input.hy = _sent.y; input.lx = _leftSent.x; input.ly = _leftSent.y; _wanted = 0; return;
            }
            var move = Vector2.ClampMagnitude(_now.Move, 1f); var a = rock.Yaw * Mathf.Deg2Rad; input.mx = Mathf.Cos(a) * move.x + Mathf.Sin(a) * move.y; input.mz = -Mathf.Sin(a) * move.x + Mathf.Cos(a) * move.y; input.up = move.y; if (move.sqrMagnitude > .1f || b.gr == _wanted || b.gl == _wanted || Time.unscaledTime > _wants) _wanted = 0; input.hold = _wanted;
        }

        // The hold under a finger.
        private void Touches()
        {
            if (Me.body.mode != Mode.Crag || _touch.Tap is not { } at || Game.Place.Crag(Me.body.on) is not { } rock) return; var near = Screen.height * .09f; for (var i = 0; i < rock.Holds.Length; i++) { var p = Look.View.WorldToScreenPoint(GorgeCragView.On(rock, rock.Holds[i].X, rock.Holds[i].Y, .05f)); if (p.z < 0f || (new Vector2(p.x, p.y) - at).magnitude is var d && d > near) continue; near = d; _wanted = i + 1; _wants = Time.unscaledTime + 2.5f; }
        }

        private void Grasp(ref GorgeInput input, bool busy)
        {
            var body = Me.body;
            if (body.mode == Mode.Crag) { Cling(ref input, busy); return; }
            var grip = Game.Place.Grip(body.on);
            var move = Vector2.ClampMagnitude(_now.Move, 1f);
            if ((_now.GripDevice == GripDevice.Legacy || _now.GripDevice == GripDevice.Keys) && GorgeCabin.CarOf(grip) is { } cabin && (grip.Winds == null || _now.Run || Mathf.Abs(move.y) > .3f))
            {
                var stops = Game.Place.Car(cabin).Stops; var rises = stops[1].y > stops[0].y ? 1 : -1; var there = busy ? 0 : move.y > .3f ? rises : move.y < -.3f ? -rises : 0;
                if (grip.Winds != null) there = busy ? 0 : grip.Id == GorgeCabin.Winch(cabin, 0) ? -1 : 1; // a winch only ever brings the cabin here
                GorgeCabin.Drive(Game, body, there, ref input, _now.Run); input.mx = input.mz = 0f; _hand = _sent = new Vector2(input.hx, input.hy); _leftHand = _leftSent = new Vector2(input.lx, input.ly); return;
            }
            bool legacy = _now.GripDevice == GripDevice.Legacy && grip != null && grip.Kind != Grip.Oar && grip.Kind != Grip.Line;
            input.loosed = busy || !legacy && !_now.CloseRight;
            input.left = !busy && (legacy ? move.sqrMagnitude > .04f : _now.CloseLeft);
            if (legacy && input.left) _leftHand = _leftSent = move;
            if (legacy && grip.Kind == Grip.Rope && grip.On != null && Game.GripOf(grip.Id) is { } hung) { input.left = false; if (move.y < -.3f) { input.loosed = busy || GorgeHand.Opens(grip, hung, -1); input.hy = body.hy; return; } }

            if ((_now.Run || legacy && grip.Kind == Grip.Rope && move.y > .3f) && !busy && Game.GripOf(body.on) is { } state)
            {
                int way = move.y < -.3f ? -1 : 1;
                bool assistBoth = legacy || input.loosed && !input.left;
                if (!input.loosed || assistBoth)
                {
                    var (x, y) = GorgeHand.Steady(grip, state, way, body.hy, GorgeGame.Tick);
                    _hand = _sent = new Vector2(x, y);
                    input.loosed = false;
                }
                if ((assistBoth && grip.Twin != null) || (!legacy && input.left))
                {
                    var left = Game.Place.Grip(grip.Twin ?? grip.Id);
                    var (x, y) = GorgeHand.Steady(left, Game.GripOf(left.Id), way, body.ly, GorgeGame.Tick);
                    _leftHand = _leftSent = new Vector2(x, y);
                    input.left = true;
                }
                else if (legacy) input.left = false;
            }

            // A slow frame spreads the stroke across the ticks it owes.
            _sent = Vector2.Lerp(_sent, _hand, 1f / _due);
            _leftSent = Vector2.Lerp(_leftSent, _leftHand, 1f / _due);
            _due = Mathf.Max(1, _due - 1);
            input.hx = _sent.x;
            input.hy = _sent.y;
            input.lx = _leftSent.x;
            input.ly = _leftSent.y;
            input.mx = input.mz = 0f;
            if (grip == null) input.at = Stroke(body, input);
        }

        // The beat is judged by when the hand began to pull, not by when the host heard of it.
        private float _pulled;
        private float Stroke(Body body, GorgeInput input)
        {
            var pulls = !input.loosed && body.hy - input.hy > .005f || input.left && body.ly - input.ly > .005f;
            if (!pulls) return _pulled = 0f;
            return _pulled > 0f ? _pulled : _pulled = Game.State.clock;
        }

        private void Tick(bool busy)
        {
            var b = Me.body; GorgeInput input; var led = Puppet?.Invoke();
            var leap = _leap && !busy; var strike = _strike && !busy; _leap = _strike = false; // a press lasts for one tick, however many ticks this frame has
            if (led.HasValue) { input = led.Value; Yaw = Mathf.LerpAngle(Yaw, input.yaw, .06f); input.pitch = Pitch; }
            else
            {
                input = Motion(b.mode, busy, leap);
                input.seq = ++_seq;
                input.strike = strike;
                input.at = strike ? Game.State.clock : 0f;
                if (GorgeHand.Held(b) != null) Grasp(ref input, busy); else if (Hauls) Haul(ref input, busy); else if (!busy && !Holds) _swing.Fill(ref input, Game.State.clock, ref _due);
            }
            Link.Step(input); Look.Next(); if (Look.Stream != null) { var eye = Look.View.transform.position; Look.Stream.Tick(Look, Game, Me.body.At, new P3(eye.x, eye.y, eye.z)); } foreach (var e in Link.Take()) Happened(e); Offer = Fight() ?? Game.Offer(Link.Me); if (Game.State.day != _day) { _day = Game.State.day; _dark = 1.35f; Yaw = Me.body.yaw; }
        }

        // What a foe drops or leaves open is gone in a second, so it goes before the door one happens to stand at.
        private GorgeOffer _fight;
        private GorgeOffer Fight()
        {
            var now = Game.FightOffer(Link.Me);
            return _fight = now != null && _fight != null && now.Verb == _fight.Verb && now.Item == _fight.Item && now.Why == _fight.Why ? _fight : now;
        }

        private Body Preview(bool busy)
        {
            if (Puppet != null || _paused || busy) return null;
            var player = Me;
            var mode = player.body.mode;
            if (mode != Mode.Walk && mode != Mode.Climb && !Mode.Aloft(mode) || Hauls) return null;
            return Game.Preview(player, Motion(mode, false, _leap), _rest, _preview) ? _preview : null;
        }

        private GorgeInput Motion(string mode, bool busy, bool leap)
        {
            var move = busy ? Vector2.zero : Vector2.ClampMagnitude(_now.Move, 1f);
            var way = Quaternion.Euler(0f, Yaw, 0f) * new Vector3(move.x, 0f, mode == Mode.Climb && !leap ? 0f : move.y); // on a rope ahead means up, until one leaps
            return new GorgeInput
            {
                mx = way.x, mz = way.z, run = _now.Run, jump = leap,
                up = mode == Mode.Climb && Mathf.Abs(move.y) > .3f ? Mathf.Sign(move.y) : 0f,
                yaw = Yaw, pitch = Pitch, raise = Lamp(busy), own = !busy && Holds && (_now.CloseLeft || _now.CloseRight)
            };
        }

        private bool Lamp(bool busy) => _now.Raise && !busy &&
            (GorgeHand.Held(Me.body) == null || _now.GripDevice != GripDevice.Legacy && (!_now.CloseLeft || !_now.CloseRight));

        private void Happened(GorgeEvent e)
        {
            Look.Happened(e); var mine = e.who == null || e.who == Link.Me; if (e.kind == "enter" || e.kind == "found") { if (mine) Hud.Sign(GorgeText.Of("level." + e.key), e.kind == "found" && GorgeText.Has("first." + e.key) ? GorgeText.Of("first." + e.key) : null); return; } var thing = e.kind == "join" || e.kind == "leave" ? Game.Find(e.who)?.name : e.key;
            if (e.kind == "end") { Hud.Note(GorgeText.Of("end." + e.key), Key + "Δίπλωσέ το"); return; } if (e.kind == "voice") { if (mine) Hud.Say(GorgeText.Of(e.key, Game.Here.FirstOrDefault(p => p.key != Link.Me)?.name ?? Me.name), 3.5f); return; }
            if (e.kind == "morning") { if (Game.State.rain) Hud.Say(GorgeText.Of("is.rain")); else if (Game.State.wind) Hud.Say(GorgeText.Of(Game.Met(GorgeGame.Tailor) ? "is.windCloth" : "is.wind"), 5f); return; } if (e.kind == "join" && mine || !GorgeText.Has("is." + e.kind) || !mine && e.kind != "join" && e.kind != "leave") return; Hud.Say(GorgeText.Of("is." + e.kind, thing), 4f, e.kind == "hunted" || e.kind == "caught" || e.kind == "robbed" || e.kind == "backAgain" || e.kind == "tookAway" || e.kind == "spilt"); // what cannot wait its turn
        }

        private float _lift; private static bool Sways => PlayerPrefs.GetInt("gorge.sway", 1) != 0; // whether running moves the picture a little
        private void Eyes(float step)
        {
            var self = Look.Actor(Link.Me); if (self == null) return; var b = Me.body; var view = Look.View.transform; var turn = Quaternion.Euler(Pitch, Yaw, 0f); var inside = Close_ && b.mode != Mode.Sleep; self.Hide(inside); Look.View.fieldOfView = Mathf.Lerp(Look.View.fieldOfView, (inside ? 70f : 58f) + (b.mode == Mode.Walk ? 4f * Mathf.InverseLerp(GorgeWalk.Pace, GorgeWalk.Run, new Vector2(b.vx, b.vz).magnitude) : 0f), 1f - Mathf.Exp(-5f * step));
            var head = self.At + Vector3.up * (b.mode == Mode.Sleep ? .8f : 1.25f - self.Sunk); if (b.mode == Mode.Walk && Sways) head.y += self.Stride.Bob * .5f; if ((head - _eye).sqrMagnitude > 9f) { _eye = head; _lift = 0f; } var tall = step > 0f ? Mathf.SmoothDamp(_eye.y, head.y, ref _lift, b.mode == Mode.Walk ? .07f : .04f, 1000f, step) : _eye.y; _eye = Vector3.Lerp(_eye, head, 1f - Mathf.Exp(-16f * step)); _eye.y = tall; /* a stair lifts the eyes smoothly */ if (inside) { view.SetPositionAndRotation(_eye + Vector3.up * .08f, turn); self.Hold(view, b.mode == Mode.Walk || b.mode == Mode.Ride, step); Shader.SetGlobalVector("_RimPeek", Vector4.zero); return; }
            var hangs = b.mode == Mode.Climb || b.mode == Mode.Hang || b.mode == Mode.Crag; var side = turn * Vector3.right; var room = hangs && _rounds != Vector2.zero ? 0f : Free(_eye, side, .5f); _aside = Mathf.Lerp(_aside, Mathf.Min(.42f, room), 1f - Mathf.Exp(-8f * step)); var centre = _eye + side * _aside; var wish = Mathf.Lerp(Game.Aboard(b) != null ? 4.6f : hangs ? 3.9f : 3.2f, 2.2f, self.Courier.Raise) * (Pitch < 0f ? 1f + Pitch / 90f : 1f); turn = Round(_eye, centre, turn, wish, hangs, step); var free = Free(centre, turn * Vector3.back, wish); _distance = free < _distance ? free : Mathf.Lerp(_distance, free, 1f - Mathf.Exp((hangs ? -8f : -3.5f) * step)); view.SetPositionAndRotation(centre + turn * Vector3.back * _distance, turn); var chest = _eye + Vector3.down * .4f; Shader.SetGlobalVector("_RimPeek", new Vector4(chest.x, chest.y, chest.z, .62f));
        }
        // Whoever hangs may have rock right behind the back. Then the eyes go round to the nearest side with room, and the hands keep their own direction.
        private Vector2 _round, _rounds; private float _looked; public float Behind => _distance;
        private Quaternion Round(Vector3 head, Vector3 centre, Quaternion turn, float wish, bool hangs, float step)
        {
            if (!hangs) _rounds = Vector2.zero;
            else if (Time.unscaledTime - _looked > .12f)
            {
                _looked = Time.unscaledTime; var best = -1f; var to = Vector2.zero; const float enough = 2.6f;
                if (Free(centre, turn * Vector3.back, wish) < enough) for (var tilt = -2; tilt <= 2; tilt++) for (var way = -5; way <= 5; way++)
                {
                    var by = new Vector2(tilt * 24f, way * 22f); var room = Free(head, Turned(by) * Vector3.back, wish); var worth = Mathf.Min(room, enough) - by.magnitude * .011f + (by == _rounds ? .15f : 0f);
                    if (worth > best) { best = worth; to = by; }
                }
                _rounds = to;
            }
            _round = Vector2.Lerp(_round, _rounds, 1f - Mathf.Exp(-9f * step)); return _round.sqrMagnitude < .01f ? turn : Turned(_round);
        }
        private Quaternion Turned(Vector2 by) => Quaternion.Euler(Mathf.Clamp(Pitch + by.x, -70f, 75f), Yaw + by.y, 0f);
        private static float Free(Vector3 from, Vector3 way, float wish) => Physics.SphereCast(from, .17f, way, out var hit, wish) ? Mathf.Max(.05f, hit.distance - .03f) : wish;

        // With thumbs the button itself says what it does.
        // The car whose crank or brake is in the hands, from inside it.
        private string Cabin => Me.body.mode == Mode.Grip && Game.Place.Grip(Me.body.on) is { Winds: null } g ? GorgeCabin.CarOf(g) : null;
        private string Key => _touch.On ? "" : "E  ";
        // The line of the day and the question are written anew only when they change.
        private (int, int, int, int, int, int) _line; private GorgeOffer _offered; private string _asks; private int Holes => Me.body.loss[Sense.Names] < .06f ? 0 : Mathf.CeilToInt(Me.body.loss[Sense.Names] * 900f);
        private void Words(float step)
        {
            var s = Game.State; var minutes = (int)s.clock % 1440; var d = s.debt; var left = d.day - s.day; var now = (s.day, minutes / 10, s.coins, d.left < 1 ? -1 : d.due, left, Holes); if (now != _line) { _line = now; var due = d.left < 1 ? "Χωρίς χρέος" : d.due < 1 ? "Δόση πληρωμένη" : $"Δόση {d.due}, " + (left <= 0 ? "ως απόψε" : left == 1 ? "ως αύριο" : $"σε {left} μέρες"); Hud.Day(Kept($"Μέρα {s.day}   {minutes / 60:00}:{minutes / 10 * 10 % 60:00}") + $"   {s.coins} λεφτά", due, d.due > 0 && left <= 0); }
            if (Look.Stream != null && !Look.Stream.Ready(Game, Me.body.At)) _dark = Mathf.Max(_dark, 1f); // nobody sees a floor that is still on its way
            var press = GorgeToll.Press(Me.body); if (!_pressed && press > .35f) { _pressed = true; Hud.Say(GorgeText.Of(Me.body.y < Me.body.even ? "press.on" : "press.up"), 5f); } else if (_pressed && press < .02f) { _pressed = false; Hud.Say(GorgeText.Of("press.off"), 3f); }
            _dark = Mathf.MoveTowards(_dark, 0f, step * .55f); Hud.Shade(Mathf.Max(Mathf.Clamp01(_dark), Hud.Open ? .45f : 0f)); var b = Me.body; Hud.Breath(b.breath / GorgeWalk.FullBreath, b.mode == Mode.Climb || b.mode == Mode.Hang || GorgeHand.Held(b) != null || b.breath < GorgeWalk.MostBreath(b) - 25f);
            string hint = null; if (Me.holding != null) hint = Key + "Άφησε το σκοινί" + (_touch.On ? "" : "\n" + GorgeText.Of(GorgeKeys.PadUpdated ? "how.hold.pad" : "how.hold")); else if (b.mode == Mode.Climb) hint = Roped(b); else if (b.mode == Mode.Hang) hint = b.again ? null : b.breath < 25f ? "Η ανάσα σου τελειώνει" : "Μπροστά για να τραβηχτείς πάνω. Πίσω για να αφεθείς."; else if (Offer != null) { if (_offered != Offer) { _offered = Offer; _asks = Key + Say(Offer); } hint = _asks; } else if (b.mode == Mode.Air && Game.Ground.Cloth && !b.open && b.rise < 0f && !_touch.On) hint = "Space  Άνοιξε το πανί";
            var button = Me.holding != null || b.mode == Mode.Walk || b.mode == Mode.Air || b.mode == Mode.Hang || b.mode == Mode.Grip || b.mode == Mode.Ride;
            _touch.Offer = button ? hint : null;
            _touch.Fight = Foe(b) || Cabin != null; _touch.Hit = Cabin != null ? GorgeText.Of("do.gear") : "Χτύπα";
            var boat = Game.Aboard(b);
            _touch.Leap = Holds ? GorgeText.Of("do.taut") : GorgeGame.TugOf(b) != 0 ? GorgeText.Of("do.letGo") : boat != null ? GorgeText.Of(b.mode == Mode.Ride ? "do.leave" : "do.letGo") : b.mode == Mode.Hang ? "Πάνω" : b.mode == Mode.Crag ? GorgeText.Of("do.fling") : b.mode == Mode.Air && Game.Ground.Cloth ? b.open ? "Μάζεψέ το" : "Άνοιξέ το" : "Πήδα";
            if (boat != null && b.mode == Mode.Ride && boat.dock >= 0 && !_touch.On && Offer?.Verb != "leave")
            {
                var leave = "Space  " + GorgeText.Of("do.leave");
                hint = hint == null ? leave : hint + "\n" + leave;
            }
            if (b.mode == Mode.Grip && Game.Place.Grip(b.on) is { } g) { var how = How(g); Hud.Hint(_touch.On ? how : how + "\n" + hint); }
            else if (b.mode == Mode.Crag) Hud.Hint(Climbs(b));
            else if (GorgeGame.TugOf(b) != 0) Hud.Hint(GorgeText.Of("how.tug" + (_touch.On ? ".thumbs" : _now.GripDevice == GripDevice.Pad ? ".pad" : "")) + (_touch.On ? "" : "\nSpace  " + GorgeText.Of("do.letGo")));
            else if (!_swing.Knows && _fight == null && GorgeSwingHand.Closest(Game, Link.Me, b, 5f) != null) Hud.Hint(GorgeText.Of("how.swing" + (_touch.On ? ".thumbs" : _swing.Pad ? ".pad" : "")));
            else Hud.Hint(_touch.On && button ? null : hint);
        }

        private float _roped; private string _rope;
        private string Roped(Body b)
        {
            if (_rope != b.on) { _rope = b.on; _roped = Time.unscaledTime; } if (b.slipping) return "Γλιστράς"; if (Hauls && Mathf.Max(b.gr > 0 ? b.tr : 0f, b.gl > 0 ? b.tl : 0f) > .7f) return GorgeText.Of("how.climb.tired"); if (b.breath < 25f) return "Η ανάσα σου τελειώνει"; if (Time.unscaledTime - _roped > 7f || Game.Place.Climb(b.on) is not { } c) return null;
            var pad = GorgeKeys.PadUpdated && !_touch.On; return GorgeText.Of(Hauls ? pad ? "how.climb.hands.pad" : "how.climb.hands" : (c.Kind == "rope" ? "how.climb.rope" : "how.climb.ladder") + (_touch.On ? ".thumbs" : pad ? ".pad" : ""));
        }

        // What a rock asks of the hands: how at first, and later only what goes wrong.
        private float _clung; private string _rock;
        private string Climbs(Body b)
        {
            if (_rock != b.on) { _rock = b.on; _clung = Time.unscaledTime; } var c = Game.Place.Crag(b.on); if (c == null) return null; if (b.gr > 0 && b.slid > .2f && c.Holds[b.gr - 1].Kind == Hold.Loose || b.gl > 0 && b.along > .2f && c.Holds[b.gl - 1].Kind == Hold.Loose) return GorgeText.Of("how.crag.loose"); if (b.breath < 25f) return "Η ανάσα σου τελειώνει"; if (Time.unscaledTime - _clung > 9f) return null;
            return GorgeText.Of("how.crag" + (_touch.On ? ".thumbs" : _now.GripDevice != GripDevice.Legacy ? ".hands" : GorgeKeys.PadUpdated ? ".pad" : "")) + (_touch.On ? "" : "\nSpace  " + GorgeText.Of("do.fling"));
        }

        private bool _padded; private string _how; private (string, bool, bool) _howOf;
        // The strong gear is worth a word only when the load hangs below, and where water does the work only to whoever cranks up all the same.
        private bool Uphill(string cabin) { var stops = Game.Place.Car(cabin).Stops; return Game.Heavy(cabin) && Game.Hangs(Game.Place.Grip(GorgeCabin.Line(cabin))) * (stops[1].y - stops[0].y) < 0f && (Game.Place.Grip(GorgeTank.Own(cabin)) == null || _now.Move.y > .3f); }

        private string How(Grip g) { if (g.Kind == Grip.Rope && g.On == null && Game.Place.Spot(g.Id.Replace(".rope", ""))?.Kind == "hoist") return GorgeText.Of("how.hoist"); if (g.Feeds is { } lift) { var tank = Game.GripOf(Game.Turned(GorgeCabin.Line(lift)) < .5f ? GorgeTank.Own(lift) : GorgeTank.Far(lift)).at; return GorgeText.Of("how.valve" + (_touch.On || _now.GripDevice == GripDevice.Pad ? "" : ".keys")) + "\n" + GorgeText.Of("water." + (tank >= GorgeTank.Full - .02f ? 4 : Mathf.Min(3, (int)(tank / GorgeCabin.Person)))); } if (GorgeCabin.CarOf(g) is { } cabin && g.Winds == null) { var low = Game.State.Has(GorgeCabin.Low(cabin)); return (!low && Uphill(cabin) ? GorgeText.Of("how.cabin.heavy") : GorgeText.Of("how.cabin" + (_touch.On ? ".thumbs" : _now.GripDevice == GripDevice.Pad ? ".pad" : _now.GripDevice == GripDevice.Keys || _now.GripDevice == GripDevice.Legacy ? ".keys" : ""))) + (_touch.On ? "" : (_now.GripDevice == GripDevice.Pad ? "\nLB  " : "\nF  ") + GorgeText.Of(low ? "do.gear.high" : "do.gear.low")); } if (g.Kind == Grip.Rope && g.On != null) return GorgeText.Of("how.weight" + (_touch.On ? ".thumbs" : _now.GripDevice == GripDevice.Pad ? ".pad" : _now.GripDevice == GripDevice.Legacy ? ".keys" : "")); if (g.Kind == Grip.Oar || g.Kind == Grip.Line) return GorgeText.Of("how." + g.Kind + (_touch.On ? ".thumbs" : _now.GripDevice == GripDevice.Pad ? ".pad" : "")); if (_now.Stick) _padded = true; else if (_now.Look.sqrMagnitude > 0f && !GorgeKeys.PadUpdated) _padded = false; var pad = _padded && !_touch.On; var of = (g.Id, _touch.On, pad); if (of != _howOf) { _howOf = of; _how = GorgeText.Of("how." + g.Kind) + GorgeText.Of(_touch.On ? "with.thumb" : pad ? "with.stick" : "with.mouse") + "." + (g.Twin != null ? " " + GorgeText.Of("how.twin").Trim() : ""); } return _how; }

        private bool Foe(Body b) { if (!_touch.On) return false; foreach (var f in Game.State.foes) if (f.act != "gone" && f.act != "leave" && (!f.ghost || f.of == Link.Me) && (f.at - b.At).Length < 9f) return true; return false; }

        private void Friends()
        {
            _friends.Clear(); if (!Link.Alone) foreach (var p in Game.State.players)
            {
                if (!p.here || p.key == Link.Me || !(Look.Actor(p.key) is { } a)) continue; var at = Look.View.WorldToScreenPoint(a.At + Vector3.up * (p.body.mode == Mode.Sleep ? 1f : 1.75f)); if (at.z < .5f || at.z > 60f) continue; _friends.Add((at, Kept(p.name), Mathf.Lerp(1f, .35f, Mathf.InverseLerp(12f, 45f, at.z))));
            }
            Hud.Names(_friends);
        }

        public string Say(GorgeOffer o)
        {
            if (o.Verb == "grip" && Game.Place.Grip(o.Target)is { } made && (made.Kind == Grip.Oar || made.Kind == Grip.Line)) return GorgeText.Of(made.Kind == Grip.Oar ? "do.oars" : "do.haul");
            if (o.Verb == "grip" && Game.Place.Grip(o.Target)?.Feeds != null) return GorgeText.Of("do.valve");
            if (o.Verb == "snatch" || o.Verb == "pull" || o.Verb == "reclaim") return GorgeText.Of("do." + o.Verb) + (o.Item != null ? ": " + GorgeText.Of(GorgeGame.PartName(o.Item)) : "");
            if (o.Verb == "climb") { var c = Game.Place.Climb(o.Target); return GorgeText.Of(Mathf.Abs(Me.body.y - c.Foot.y) < 1f ? "do.climbUp" : "do.climbDown") + (c.Kind == "rope" ? " από το σκοινί" : " τη σκάλα"); }
            if (o.Verb == "ride" && Game.Place.Car(o.Target) is { } car && GorgeText.Has("do." + car.Look)) return GorgeText.Of("do." + car.Look); if (o.Verb == "lever" && o.Target == "bell") return GorgeText.Of("do.bell"); if (o.Verb == "grab" && o.Item != null) return GorgeText.Of("do.grab") + ": " + Kept(GorgeText.Of(o.Item));
            var words = GorgeText.Of("do." + o.Verb); if (o.Item == GorgeItems.Coffee) return words + " έναν ζεστό καφέ, 9 λεφτά"; return o.Item != null ? words + ": " + GorgeText.Of(o.Item) : words;
        }

        // ---- doing things ----

        public void Use()
        {
            if (Me.holding != null) { Act("holdRope", Me.holding); return; } var o = Offer; if (o == null) return; if (!o.Ok) { Hud.Say(GorgeText.Of(o.Why), 2.5f); return; }
            switch (o.Verb) { case "chest": Chest(o.Target); return; case "shop": Shop(o.Target); return; case "cook": Stove(o.Target); return; case "hoist": Hoist(o.Target); return; case "pay": Lender(o.Target); return; case "rope": Rope(o.Target); return; case "bench": Bench(o.Target); return; case "job": Job(o.Target); return; case "catch": Act("climb", o.Target); return; default: Act(o.Verb, o.Target, o.Item); return; }
        }

        private void Act(string verb, string target = null, string item = null, int n = 1, Action then = null) => Link.Do(new GorgeAct { verb = verb, target = target, item = item, n = n }, r =>
        {
            if (r.Ok && verb == "read") Hud.Note(GorgeText.Of(r.Key), Key + "Δίπλωσέ το"); else if (!string.IsNullOrEmpty(r.Key)) Hud.Say(GorgeText.Of(r.Key), verb == "answer" || verb == "talk" || verb == "name" ? 6f : 3f, verb == "answer" || verb == "talk"); // who speaks now is not kept waiting by what was said before
            then?.Invoke();
        });

        private void Panel(string id, string title, string under, List<PanelRow> rows) { _open = id; if (rows.Count == 0) rows.Add(new PanelRow { Text = "Δεν υπάρχει τίποτα εδώ.", Off = true }); rows.Add(new PanelRow { Text = "Κλείσε", Do = Hud.Close }); Hud.List(title, under, rows, () => { _open = null; _paused = false; AudioListener.pause = false; }); }
        private string Load => $"Καλάθι {GorgeItems.Weight(Me.basket)} από {Game.Room}"; private static string Times(int n) => n > 1 ? "×" + n : null;
        private static bool Food(string id) { var k = GorgeItems.Of(id)?.Kind; return k == "food" || k == "crop"; }

        public void Bag()
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray())
            {
                var id = s.id; if (Food(id)) rows.Add(new PanelRow { Text = "Φάε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("eat", null, id, 1, Bag) }); else if (id == GorgeItems.Coffee) rows.Add(new PanelRow { Text = "Πιες: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("drink", null, id, 1, Bag) });
                else if (id == GorgeItems.Parcel) foreach (var x in Game.State.parcels) { if (x.by == Link.Me) rows.Add(new PanelRow { Text = "Δέμα: " + House(x.to), Value = x.left > 0f ? $"{Mathf.CeilToInt(x.left)} λεπτά" : "άργησε", Off = true }); } else if (id == GorgeItems.Box) rows.Add(new PanelRow { Text = "Κλειστό κουτί: " + House(Game.State.hunt.to), Value = $"{Game.State.hunt.pay} λεφτά", Off = true }); else rows.Add(new PanelRow { Text = GorgeText.Of(id), Value = Times(s.n), Off = true });
            }
            Panel("bag", "Το καλάθι σου", Load + (Me.fed ? ". Έχεις φάει δικό σου φαγητό σήμερα." : ". Σήμερα δεν έχεις φάει κάτι δικό σου."), rows);
        }
        public string House(string spot) => spot == "houseA" ? "απέναντι, το αριστερό σπίτι" : spot == "houseB" ? "απέναντι, δίπλα στη σκάλα" : spot == "houseC" ? "απέναντι, το χαμηλό" : spot == "houseD" ? "στο σοκάκι, κάτω από την πλατεία" : "απέναντι, με το κάτω τελεφερίκ";

        private void Chest(string at)
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray()) { var id = s.id; if (GorgeItems.Of(id)?.Kind == "parcel") continue; var n = s.n; rows.Add(new PanelRow { Text = "Βάλε: " + GorgeText.Of(id), Value = Times(n), Do = () => Act("put", at, id, n, () => Chest(at)) }); }
            foreach (var s in Game.State.chest.ToArray()) { var id = s.id; rows.Add(new PanelRow { Text = "Πάρε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("take", at, id, 1, () => Chest(at)) }); } Panel("chest", "Μπαούλο", Load, rows);
        }

        private void Shop(string at)
        {
            var rows = new List<PanelRow>(); foreach (var s in Me.basket.ToArray()) { var id = s.id; var price = Game.Price(id); if (price < 1) continue; var n = s.n; rows.Add(new PanelRow { Text = "Πούλησε: " + GorgeText.Of(id), Small = id == Game.Wanted ? "Το ζητάνε σήμερα." : null, Value = n > 1 ? $"{n} × {price} λεφτά" : $"{price} λεφτά", Do = () => Act("sell", at, id, n, () => Shop(at)) }); }
            foreach (var d in GorgeItems.All.Where(i => i.Cost > 0)) { var id = d.Id; rows.Add(new PanelRow { Text = "Αγόρασε: " + GorgeText.Of(id), Value = $"{d.Cost} λεφτά", Off = Game.State.coins < d.Cost, Do = () => Act("buy", at, id, 1, () => Shop(at)) }); } Panel("shop", "Μαγαζί", $"Έχεις {Game.State.coins} λεφτά. {Load}." + (Game.Wanted == null ? "" : " " + GorgeText.Of("shop.wanted", GorgeText.Of(Game.Wanted))), rows);
        }

        private void Stove(string at)
        {
            var rows = new List<PanelRow>(); foreach (var d in GorgeItems.Dishes) { var id = d.Id; var short_ = d.Needs.Any(n => GorgeItems.Count(Me.basket, n.id) + GorgeItems.Count(Game.State.chest, n.id) < n.n); rows.Add(new PanelRow { Text = GorgeText.Of(id), Value = string.Join(", ", d.Needs.Select(n => n.n + " " + GorgeText.Of(n.id))), Off = short_, Do = () => Act("cook", at, id, 1, () => Stove(at)) }); } Panel("stove", "Κουζίνα", "Παίρνεις τα υλικά από το καλάθι και το μπαούλο.", rows);
        }

        private void Bench(string at)
        {
            var rows = new List<PanelRow>(); foreach (var w in GorgeGame.Works)
            {
                var id = w.Id; var built = Game.Built(id); var lacks = w.Needs != null && GorgeItems.Count(Me.basket, w.Needs) + GorgeItems.Count(Game.State.chest, w.Needs) < 1; var small = built || w.Needs == null ? GorgeText.Of("why." + id) : GorgeText.Of("why." + id) + (lacks ? " Σου λείπει: " : " Θέλει: ") + GorgeText.Of(w.Needs) + ".";
                rows.Add(new PanelRow { Text = GorgeText.Of("home." + id), Small = small, Value = built ? "το έχεις" : $"{w.Cost} λεφτά", Off = built || lacks || Game.State.coins < w.Cost, Do = () => Act("build", at, id, 1, () => Bench(at)) });
            }
            Panel("bench", "Ο πάγκος", $"Έχεις {Game.State.coins} λεφτά.", rows);
        }

        private void Job(string at) { var h = Game.State.hunt; if (h.to == null) return; Panel("job", "Ένα κλειστό κουτί", GorgeText.Of("job.what"), new List<PanelRow> { new PanelRow { Text = "Πάρε το κουτί", Small = "Για " + House(h.to) + ".", Value = $"{h.pay} λεφτά", Do = () => { Hud.Close(); Act("job", at); } } }); }

        private void Rope(string at) => Panel("rope", "Το σκοινί", "Ανεβαίνει ως τη φάρμα.", new List<PanelRow> { new PanelRow { Text = GorgeText.Of("do.tug"), Do = () => { Hud.Close(); Act("tug", at); } }, new PanelRow { Text = GorgeText.Of("do.cut"), Do = () => { Hud.Close(); Act("cut", at); } } });

        // Whoever has lost names reads them with holes: always the same holes, so that it feels like forgetting.
        private string Kept(string words)
        {
            var lost = Me.body.loss[Sense.Names]; if (lost < .06f) return words; var c = words.ToCharArray(); for (var i = 0; i < c.Length; i++) if (char.IsLetterOrDigit(c[i]) && ((i * 7919 + c[i] * 104729 + c.Length * 31) % 1000 + 1000) % 1000 < lost * 900f) c[i] = '·'; return new string(c);
        }

        private void Hoist(string at)
        {
            var h = Game.State.hoists.First(x => x.id == at); if (h.left > 0f) { Hud.Close(); return; } var rows = new List<PanelRow>(); if (h.load.Count > 0) rows.Add(new PanelRow { Text = "Στείλε το πάνω", Value = string.Join(", ", h.load.Select(s => GorgeText.Of(s.id))), Do = () => Act("send", at, null, 1, Hud.Close) });
            foreach (var s in Me.basket.ToArray()) { var id = s.id; if (GorgeItems.Of(id)?.Kind == "parcel") continue; rows.Add(new PanelRow { Text = "Φόρτωσε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("load", at, id, 1, () => Hoist(at)) }); } foreach (var s in h.load.ToArray()) { var id = s.id; rows.Add(new PanelRow { Text = "Βγάλε: " + GorgeText.Of(id), Value = Times(s.n), Do = () => Act("unload", at, id, 1, () => Hoist(at)) }); }
            var risk = Game.Risk(at); Panel("hoist", "Αναβατόριο", risk > 0f ? (Game.Turned(GorgeHoist.Rope(at)) < GorgeHoist.Least ? GorgeText.Of("no.hoistWeight") + " " : "") + "Στον δρόμο μπορεί κάποιος να πάρει κάτι." : (Game.Turned(GorgeHoist.Rope(at)) < GorgeHoist.Least ? GorgeText.Of("no.hoistWeight") + " " : "") + "Κάποιος δικός σου περιμένει πάνω. Θα φτάσουν όλα.", rows);
        }

        private void Lender(string at)
        {
            var d = Game.State.debt; var rows = new List<PanelRow>(); if (d.due > 0) rows.Add(new PanelRow { Text = "Πλήρωσε τη δόση", Value = $"{d.due} λεφτά", Off = Game.State.coins < d.due, Do = () => Act("pay", at, null, d.due, () => Lender(at)) });
            foreach (var n in new[] { 20, 100 }) { var k = Mathf.Min(n, d.left); if (d.left > 0) rows.Add(new PanelRow { Text = "Δώσε απέναντι στο χρέος", Value = $"{k} λεφτά", Off = Game.State.coins < k, Do = () => Act("pay", at, null, k, () => Lender(at)) }); } Panel("pay", "Ο δανειστής", d.left > 0 ? $"Χρωστάς {d.left} λεφτά. Έχεις {Game.State.coins}." : "Δεν χρωστάς τίποτα.", rows);
        }

        public void Pause()
        {
            _paused = true; AudioListener.pause = Link.Alone; string Share(float v) => Mathf.RoundToInt(v * 100f) + "%"; void Turn(string key, float now, float[] steps, Action<float> set) { var i = Array.FindIndex(steps, v => v > now + .01f); var v = steps[i < 0 ? 0 : i]; PlayerPrefs.SetFloat(key, v); set(v); Pause(); }
            var rows = new List<PanelRow> { new PanelRow { Text = "Παρέα", Value = Link.Alone ? "παίζεις μόνος" : GorgeWire.Shown((Link as GorgeTogether)?.Farm), Do = Company }, new PanelRow { Text = "Κάμερα", Value = Close_ ? "από τα μάτια σου" : "πίσω σου", Do = () => { Close_ = !Close_; PlayerPrefs.SetInt("gorge.eyes", Close_ ? 1 : 0); Pause(); } }, new PanelRow { Text = "Ταχύτητα ματιάς", Value = Share(_sensitivity), Do = () => Turn("gorge.look", _sensitivity, new[] { .4f, .7f, 1f, 1.4f, 2f }, v => _sensitivity = v) }, new PanelRow { Text = "Ήχος", Value = Share(AudioListener.volume), Do = () => Turn("gorge.sound", AudioListener.volume, new[] { 0f, .25f, .5f, .8f, 1f }, v => AudioListener.volume = v) }, new PanelRow { Text = "Γραφικά", Value = GorgeQuality.Names[GorgeQuality.Level], Do = () => { GorgeQuality.Set((GorgeQuality.Level + 2) % 3, Look); Pause(); } }, new PanelRow { Text = "Βγες από το παιχνίδι", Value = "αποθηκεύεται", Do = Application.Quit } };
            Panel("pause", Link.Alone ? "Παύση" : "Μενού", _touch.On ? "Αριστερός αντίχειρας για περπάτημα, δεξιός για να κοιτάς γύρω σου. Όταν σφυρίζεις, απαντάει ό,τι κρύβεται κοντά." : "WASD περπάτημα, Shift τρέξιμο, Space άλμα, Q σφύριγμα, E ό,τι βλέπεις μπροστά σου, Tab το καλάθι, V κάμερα, δεξί κλικ η λάμπα.", rows);
        }

        private string _name, _server, _code;
        private void Company()
        {
            void Keep() { PlayerPrefs.SetString("gorge.name", _name); PlayerPrefs.SetString("gorge.server", _server); }
            if (Link is GorgeTogether with)
            {
                var here = new List<PanelRow>(); foreach (var p in Game.Here) here.Add(new PanelRow { Text = p.name, Value = p.key == Link.Me ? "εσύ" : Where(p.body), Off = true }); here.Add(new PanelRow { Text = "Αντίγραψε τον κωδικό", Value = GorgeWire.Shown(with.Farm), Do = () => { GUIUtility.systemCopyBuffer = with.Farm; Hud.Say("Ο κωδικός αντιγράφηκε."); Hud.Close(); } });
                here.Add(new PanelRow { Text = "Γύρνα στη δική σου φάρμα", Do = Home }); Panel("company", "Παρέα", "Δώσε τον κωδικό σε όποιον θέλεις μαζί σου. Η φάρμα αποθηκεύεται στον διακομιστή.", here); return;
            }
            _name ??= PlayerPrefs.GetString("gorge.name", ""); _server ??= PlayerPrefs.GetString("gorge.server", "127.0.0.1:5280"); _code ??= PlayerPrefs.GetString("gorge.farm", "");
            Panel("company", "Παρέα", "Μια κοινή φάρμα για ως τέσσερις. Η δική σου σε περιμένει όπως την άφησες.", new List<PanelRow>
            {
                new PanelRow { Text = "Το όνομά σου", Value = _name, Most = 16, Write = s => _name = s }, new PanelRow { Text = "Διακομιστής", Value = _server, Most = 120, Write = s => _server = s }, new PanelRow { Text = "Κωδικός φάρμας", Value = GorgeWire.Shown(_code), Most = 12, Write = s => _code = s },
                new PanelRow { Text = "Μπες στη φάρμα", Do = () => { Keep(); if (string.IsNullOrWhiteSpace(_code)) Hud.Say("Γράψε τον κωδικό της φάρμας."); else Call(_server, _code, _name); Hud.Close(); } }, new PanelRow { Text = "Άνοιξε καινούρια κοινή φάρμα", Do = () => { Keep(); Call(_server, null, _name); Hud.Close(); } }
            });
        }
        private static string Where(Body b) => b.mode == Mode.Sleep ? "κοιμάται" : b.mode == Mode.Climb ? "σκαρφαλώνει" : b.mode == Mode.Air ? "στον αέρα" : b.mode == Mode.Hang ? "κρέμεται από μια άκρη" : b.mode == Mode.Crag ? "ανεβαίνει τον βράχο" : b.mode == Mode.Ride ? "στο τελεφερίκ" : b.mode == Mode.Grip ? "δουλεύει με τα χέρια" : GorgeMap.Place.LevelAt(b.At)?.Id switch { "farm" => "στη φάρμα", "town" => "στην πόλη", "fronts" => "στις προσόψεις", "rave" => "στη γιορτή", "forest" => "στο δάσος", "stage" => "στα παρασκήνια", "sea" => "στη θάλασσα", _ => "στον πάτο" };

        // On a phone the farm at home is written the moment the game goes out of sight. A shared one is written by its host.
        private void OnApplicationPause(bool away) { if (away) _home?.Save(); }
        private void OnApplicationQuit() { _calling?.Close(); if (Link is GorgeTogether t) { t.Close(); System.Threading.Thread.Sleep(150); } _home?.Save(); } // the goodbye needs a moment to leave
    }
}
