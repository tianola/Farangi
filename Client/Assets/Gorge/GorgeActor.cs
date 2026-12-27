using System.Collections.Generic;
using StorybookFarm.Rim;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StorybookFarm.Gorge
{
    /// <summary>One player's body on the screen. The rules say where it is, this says how it holds itself.</summary>
    public sealed class GorgeActor : MonoBehaviour
    {
        public RimCourier Courier; public bool Holds; public Vector3 Was, Now; private float _face; private Vector3 _shown, _off; private bool _begun; private Renderer[] _skins; private UnityEngine.Rendering.ShadowCastingMode[] _casts;
        public GameObject Taller, Box, Feathers, Cloth; private float _spread, _air; private Vector3 _shoulder; private bool _hidden, _held, _pulls; public Vector3? HandL, HandR; /* what they hold on a mechanism, in the world */ private readonly List<Renderer> _own = new List<Renderer>(); // worn because of what was built or taken
        public void Wear(bool taller, bool box, bool feathers) { void On(GameObject o, bool on) { if (o != null && o.activeSelf != on) o.SetActive(on); } On(Taller, taller); On(Box, box); On(Feathers, feathers); }
        public readonly GorgeStride Stride = new GorgeStride(); public GorgeGround Ground; public float Load;
        public Vector3 At => _shown; public float Face => _face; public int Steps => Courier.Steps;

        public void Next(Body b) { Was = Now; Now = new Vector3(b.x, b.y, b.z); if (!_begun || (Now - Was).sqrMagnitude > 4f) { Was = Now; _begun = true; _face = b.yaw; } }

        public void Show(Body b, Climb climb, float part, float step, float lookYaw, float lookPitch, bool raise, Vector3? carried = null, bool projected = false)
        {
            var before = _shown; _shown = projected ? new Vector3(b.x, b.y, b.z) : Vector3.Lerp(Was, Now, part); _off = carried is { } seat ? seat - _shown : Vector3.Lerp(_off, Vector3.zero, 1f - Mathf.Exp(-9f * step)); if (_off.sqrMagnitude > 9f) _off = Vector3.zero; _shown += _off; if (b.mode == Mode.Climb && climb != null) { var up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(climb.Tall - .8f, climb.Tall, _shown.y - climb.Foot.y)); var line = Mathf.InverseLerp(climb.Foot.y, climb.Head.y, _shown.y); float outX = _shown.x - Mathf.Lerp(climb.Foot.x, climb.Head.x, line), outZ = _shown.z - Mathf.Lerp(climb.Foot.z, climb.Head.z, line); _shown.x = Mathf.Lerp(climb.Foot.x, climb.Head.x, up) + outX; _shown.z = Mathf.Lerp(climb.Foot.z, climb.Head.z, up) + outZ; } // outside the edge until the hands reach the top
            if ((before - _shown).sqrMagnitude > 4f) { before = _shown; Stride.Rest(Courier); } var wish = b.yaw; var climbing = b.mode == Mode.Climb && climb != null;
            if (climbing) wish = Mathf.Atan2(climb.Head.x - climb.Foot.x, climb.Head.z - climb.Foot.z) * Mathf.Rad2Deg; var was = _face; _face = Mathf.MoveTowardsAngle(_face, wish, step * 520f); transform.SetPositionAndRotation(_shown, Quaternion.Euler(0f, _face, 0f));
            var gone = _shown - before; gone.y = 0f; var speed = b.mode == Mode.Walk && step > 0f ? gone.magnitude / step : 0f; var look = new Vector2(Mathf.DeltaAngle(_face, lookYaw), lookPitch - 8f); if (Mathf.Abs(look.x) > 110f) look.x = 0f; var walks = b.mode == Mode.Walk && !_sits && _low <= 0f; if (walks) Stride.Walk(Courier, Ground, before, _shown, step, Load, b.skids); else Stride.Rest(Courier); Courier.Tick(step, speed, step > 0f ? Mathf.DeltaAngle(was, _face) / step : 0f, raise && !climbing, look, step > 0f ? Mathf.Clamp((_shown.y - before.y) / step, -1f, 1f) * -.3f : 0f); if (walks) { Stride.Pose(step, Load, Mathf.InverseLerp(25f, 5f, b.breath)); Falling(step); } else _fell = 0f;
            _air = Mathf.MoveTowards(_air, b.mode == Mode.Air ? 1f : 0f, step * 7f); _spread = Mathf.MoveTowards(_spread, b.mode == Mode.Air && b.open ? 1f : 0f, step * 5f); if (Cloth != null) { if (Cloth.activeSelf != _spread > 0f) Cloth.SetActive(_spread > 0f); if (_spread > 0f) { var t = Time.time; Cloth.transform.localScale = new Vector3(.25f + .75f * _spread, .5f + .5f * _spread + .04f * Mathf.Sin(t * 9f), .25f + .75f * _spread); Cloth.transform.localRotation = Quaternion.Euler(4f * Mathf.Sin(t * 2.3f), 0f, 5f * Mathf.Sin(t * 1.7f)); } }
            Close(b.mode == Mode.Crag || b.mode == Mode.Climb); Sitting(step); if (b.mode == Mode.Grip || Holds) Pulling(); else if (b.mode == Mode.Hang) Hanging(b); else if (b.mode == Mode.Over) Vaulting(b); else if (b.mode == Mode.Crag && Rock != null) Clinging(b, step); else if (_tugs) Tugging(step); else if (_swings) Swinging(); else if (_pulls) { _pulls = false; Courier.ArmL.localScale = Courier.ArmR.localScale = Courier.LegL.localScale = Courier.LegR.localScale = Vector3.one; } if (climbing) { if (HandL != null && HandR != null) Clinging(b, step); else Climbing(b.along, b.slipping); } else if (_air > 0f && b.mode != Mode.Sleep && b.mode != Mode.Hang && b.mode != Mode.Over && b.mode != Mode.Crag) Flying(b); else if (b.mode == Mode.Sleep) { transform.rotation = Quaternion.Euler(-88f, 180f, 0f); transform.position = _shown + new Vector3(-1.4f, .62f, .2f); }
        }

        // The arm ends where the hand is. What is missing between the shoulder and the hand is made up by the arm, a little.
        private static void Reach(Transform arm, Vector3 from, Vector3 hand, Vector3 side) { var way = hand - from; arm.localScale = new Vector3(1f, Mathf.Clamp(way.magnitude / .335f, .7f, 2.2f), 1f); arm.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.Cross(way, side), -way)); }

        private const float RollTime = .5f, HandTime = .45f;
        private float _fell; private bool _rolls;
        /// <summary>A hard landing: over the shoulder and on, or down on one hand.</summary>
        public void Fell(bool rolls) { _rolls = rolls; _fell = rolls ? RollTime : HandTime; }

        // Bends the back at the hips and not at the soles.
        private static Vector3 About(float bend) { var hip = new Vector3(0f, .45f, 0f); return hip - Quaternion.Euler(bend, 0f, 0f) * hip; }

        private void Falling(float step)
        {
            if (_fell <= 0f) return; _fell = Mathf.Max(0f, _fell - step); var c = Courier;
            if (!_rolls)
            {
                var deep = Mathf.Sin(Mathf.PI * Mathf.Sqrt(_fell / HandTime)); var down = Vector3.down * (.17f * deep); c.Body.localPosition += down + About(44f * deep); c.LegL.localPosition += down; c.LegR.localPosition += down; c.LegL.localScale = c.LegR.localScale = new Vector3(1f, 1f - .38f * deep, 1f);
                c.Body.localRotation = Quaternion.Slerp(c.Body.localRotation, Quaternion.Euler(44f, -10f, 0f), deep); c.ArmR.localRotation = Quaternion.Slerp(c.ArmR.localRotation, Quaternion.Euler(-12f, 0f, 6f), deep); c.ArmL.localRotation = Quaternion.Slerp(c.ArmL.localRotation, Quaternion.Euler(34f, 0f, -38f), deep); return;
            }
            // The body folds, goes over at the height of a ball, and unfolds only once the feet are under it again.
            var part = 1f - _fell / RollTime; var tuck = Mathf.SmoothStep(0f, 1f, part / .2f) * Mathf.SmoothStep(0f, 1f, (1f - part) / .25f); var over = 360f * Mathf.SmoothStep(0f, 1f, part / .82f);
            c.Body.localPosition += About(58f * tuck); c.Body.localRotation = Quaternion.Slerp(c.Body.localRotation, Quaternion.Euler(58f, 0f, 0f), tuck); c.LegL.localRotation = Quaternion.Slerp(c.LegL.localRotation, Quaternion.Euler(-70f, 4f, 0f), tuck); c.LegR.localRotation = Quaternion.Slerp(c.LegR.localRotation, Quaternion.Euler(-58f, -4f, 0f), tuck); c.LegL.localScale = c.LegR.localScale = new Vector3(1f, 1f - .3f * tuck, 1f); c.ArmL.localRotation = Quaternion.Slerp(c.ArmL.localRotation, Quaternion.Euler(-78f, 0f, 24f), tuck); c.ArmR.localRotation = Quaternion.Slerp(c.ArmR.localRotation, Quaternion.Euler(-78f, 0f, -24f), tuck);
            var turn = Quaternion.AngleAxis(over, transform.right) * Quaternion.AngleAxis(14f * tuck, transform.forward); var middle = Vector3.up * .52f; transform.position += Vector3.up * Mathf.Lerp(.52f, .36f, tuck) - turn * middle; transform.rotation = turn * transform.rotation;
        }

        private float _low, _row; private bool _sits;
        public const float Low = .40f; // how far the hips come down on a bench
        public float Sunk => _low * Low;
        /// <summary>On a bench of a boat. Row is where the hands are on their way, one far and minus one at the chest.</summary>
        public void Sits(bool on, float row) { _sits = on; _row = row; }

        // The legs reach forward along the planks, and the back goes with the oars.
        private void Sitting(float step)
        {
            _low = Mathf.MoveTowards(_low, _sits ? 1f : 0f, step * 3f); if (_low <= 0f) return; var c = Courier; var k = Mathf.SmoothStep(0f, 1f, _low); var down = Vector3.down * (Low * k); c.Body.localPosition += down; c.LegL.localPosition += down; c.LegR.localPosition += down;
            c.Body.localRotation = Quaternion.Slerp(c.Body.localRotation, Quaternion.Euler(6f + 15f * _row, 0f, 0f), k); c.LegL.localRotation = Quaternion.Slerp(c.LegL.localRotation, Quaternion.Euler(-80f, -7f, 0f), k); c.LegR.localRotation = Quaternion.Slerp(c.LegR.localRotation, Quaternion.Euler(-80f, 7f, 0f), k);
        }

        // Both feet stand, the back leans against what the hands do.
        private void Pulling()
        {
            var c = Courier; _pulls = true; var low = HandR is { } r ? Mathf.Clamp((_shown.y + GorgeReach.Centre.y - r.y) / GorgeReach.Arm, -1f, 1f) : 0f; var over = HandR is { } q ? Mathf.Clamp(Vector3.Dot(q - _shown, transform.right) / GorgeReach.Arm, -1f, 1f) : 0f; if (_low <= 0f) { c.Body.localRotation = Quaternion.Euler(7f + 9f * low, 6f * over, -4f * over); c.LegL.localRotation = Quaternion.Euler(-13f, 7f, 0f); c.LegR.localRotation = Quaternion.Euler(15f, -7f, 0f); }
            if (HandR is { } right) Reach(c.ArmR, c.ArmR.position, right, transform.right); if (HandL is { } left) Reach(c.ArmL, c.ArmL.position, left, transform.right); else c.ArmL.localScale = Vector3.one; c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        // Both hands on the edge and the legs loose under it. On the way up they push at the planks, then the chest goes over and a knee comes after it.
        private void Hanging(Body b)
        {
            var c = Courier; var ahead = transform.forward; var edge = new Vector3(b.leap.x, b.leap.y + .02f, b.leap.z) - ahead * .32f; var side = transform.right * .17f; HandL = edge - side; HandR = edge + side; _pulls = true;
            var up = Mathf.SmoothStep(0f, 1f, b.along / .6f); var over = Mathf.SmoothStep(0f, 1f, (b.along - .55f) / .3f) * Mathf.SmoothStep(0f, 1f, (1f - b.along) / .15f); var loose = 1f - up; var t = Time.time; var kick = Mathf.Sin(b.along * 16f) * up * (1f - over);
            c.Body.localRotation = Quaternion.Euler(-5f * loose + 14f * up + 34f * over, 0f, 2.5f * loose * Mathf.Sin(t * 1.9f)); c.LegL.localRotation = Quaternion.Euler(loose * (8f + 9f * Mathf.Sin(t * 1.9f)) + 34f * kick + 30f * over, 5f, 0f); c.LegR.localRotation = Quaternion.Euler(loose * (3f + 9f * Mathf.Sin(t * 1.9f + 1.1f)) - 34f * kick - 88f * over, -5f, 0f);
            Reach(c.ArmR, c.ArmR.position, HandR.Value, transform.right); Reach(c.ArmL, c.ArmL.position, HandL.Value, transform.right); c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        /// <summary>The rock this body hangs on, and where its feet stand on it.</summary>
        public Crag Rock; public Vector3? FootL, FootR; private Vector3 _footL, _footR, _handL, _handR, _lean; private string _clings;

        // Every hand and foot goes to its own place on the rock. The chest leans towards the hand that is on its way, and the hips stay low while the arms are straight.
        private void Clinging(Body b, float step)
        {
            var c = Courier; _pulls = true; if (FootL is not { } fl || FootR is not { } fr || HandL is not { } hl || HandR is not { } hr) return; if (_clings != b.on || (_handL - hl).sqrMagnitude > 4f) { _clings = b.on; _footL = fl; _footR = fr; _handL = hl; _handR = hr; _lean = Vector3.zero; }
            var k = 1f - Mathf.Exp(-16f * step); _handL = Vector3.Lerp(_handL, hl, k); _handR = Vector3.Lerp(_handR, hr, k); _footL = Vector3.MoveTowards(_footL, fl, step * 2.6f); _footR = Vector3.MoveTowards(_footR, fr, step * 2.6f);
            Vector3 Short(Vector3 from, Vector3 hand) { var way = hand - from; return way * Mathf.Max(0f, 1f - .66f / Mathf.Max(.01f, way.magnitude)); } var pull = (b.gr > 0 ? Short(c.ArmR.position - _lean, _handR) : Vector3.zero) + (b.gl > 0 ? Short(c.ArmL.position - _lean, _handL) : Vector3.zero); _lean = Vector3.Lerp(_lean, Vector3.ClampMagnitude(pull * (b.gr > 0 && b.gl > 0 ? .5f : 1f), .4f), k); transform.position = _shown + _lean;
            var across = Vector3.Dot((_handR + _handL) * .5f - transform.position, transform.right); var high = Mathf.Clamp01((Mathf.Max(_handL.y, _handR.y) - _shown.y - 1f) / .8f); var shakes = b.breath < 25f ? Mathf.Sin(Time.time * 31f) * (25f - b.breath) * .05f : 0f; c.Body.localRotation = Quaternion.Euler(-4f - 7f * high + shakes, 10f * Mathf.Clamp(across, -1f, 1f), -22f * Mathf.Clamp(across, -.7f, .7f));
            Reach(c.ArmR, c.ArmR.position, _handR, transform.right); Reach(c.ArmL, c.ArmL.position, _handL, transform.right); Tread(c.LegL, _footL); Tread(c.LegR, _footR); c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.27f, .12f, -.42f), transform.rotation); // behind, because a flame that touches the rock lights a square of it
        }
        private void Tread(Transform leg, Vector3 foot) { var way = foot - leg.position; leg.localScale = new Vector3(1f, Mathf.Clamp(way.magnitude / .42f, .55f, 1.25f), 1f); leg.rotation = Quaternion.LookRotation(Vector3.Cross(way, transform.right), -way); }

        // The left hand stays where it came down while the body goes past it, and both legs swing by on the other side.
        private void Vaulting(Body b)
        {
            var c = Courier; _pulls = true; var t = b.along; var arc = Mathf.Sin(Mathf.PI * t); var on = Mathf.SmoothStep(0f, 1f, t / .2f) * Mathf.SmoothStep(0f, 1f, (.85f - t) / .2f); var long_ = new Vector3(b.vx, 0f, b.vz) * b.slid; var end = new Vector3(b.leap.x, b.top, b.leap.z); var hand = end - long_ * .5f + Vector3.up * (b.rise + .32f) - transform.right * .24f;
            c.Body.localRotation = Quaternion.Euler(26f * arc, -8f * arc, 20f * arc); c.LegL.localRotation = Quaternion.Euler(-30f - 40f * arc, 0f, 34f * arc); c.LegR.localRotation = Quaternion.Euler(-10f - 66f * arc, 0f, 40f * arc); c.LegL.localScale = c.LegR.localScale = new Vector3(1f, 1f - .22f * arc, 1f); c.ArmR.localRotation = Quaternion.Euler(-60f * arc, 0f, 50f * arc);
            var free = c.ArmL.position + transform.rotation * new Vector3(-.08f, -.30f, .10f); HandL = Vector3.Lerp(free, hand, on); HandR = null; Reach(c.ArmL, c.ArmL.position, HandL.Value, transform.right);
        }

        private bool _tugs; private float _effort, _brace;
        /// <summary>Pulls something out of a foe. Effort is 1 with the whole weight in it, below 0 while it drags the body along.</summary>
        public void Tugs(bool on, float effort) { if (on && !_tugs) _brace = _effort = 0f; _tugs = on; _effort = effort; }

        // One foot against the ground in front, the hips low and behind it, and the back pulls. Without a grip on it the body straightens to reach.
        private void Tugging(float step)
        {
            _brace = Mathf.Lerp(_brace, _effort, 1f - Mathf.Exp(-12f * step)); Pulling(); var c = Courier; var back = Mathf.Max(0f, _brace); var down = Vector3.down * (.05f + .07f * back); c.LegL.localPosition += down; c.LegR.localPosition += down; c.Body.localPosition += down + new Vector3(0f, 0f, -.10f * back);
            c.Body.localRotation = Quaternion.Euler(_brace > 0f ? 10f - 32f * back : 10f - 22f * _brace, 5f * Mathf.Sin(_brace * 3f), 0f); c.LegL.localRotation = Quaternion.Euler(-20f - 16f * back, 6f, 0f); c.LegR.localRotation = Quaternion.Euler(18f - 10f * back, -8f, 0f);
            if (HandR is { } right) Reach(c.ArmR, c.ArmR.position, right, transform.right); if (HandL is { } left) Reach(c.ArmL, c.ArmL.position, left, transform.right); c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        private bool _swings; private Vector3 _front, _back; private float _twist;
        /// <summary>A tool in both hands, held up to strike. The hands are measured from the feet.</summary>
        public void Swings(bool on, Vector3 right, Vector3 left, float twist) { _swings = on; _front = right; _back = left; _twist = twist; }

        // The legs go on with what they do. The shoulders turn after the head of the tool.
        private void Swinging()
        {
            var c = Courier; _pulls = true; c.Body.localRotation *= Quaternion.Euler(7f, 26f * _twist, -5f * _twist); HandR = transform.TransformPoint(_front); HandL = transform.TransformPoint(_back); Reach(c.ArmR, c.ArmR.position, HandR.Value, transform.right); Reach(c.ArmL, c.ArmL.position, HandL.Value, transform.right); c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        // Arms out and knees up in a leap; both hands on the cloth and the legs hanging under it.
        private void Flying(Body b)
        {
            var c = Courier; var t = Time.time; var up = Mathf.Clamp(b.rise / 4f, -1f, 1f); Quaternion To(Transform part, Vector3 leap, Vector3 cloth) => Quaternion.Slerp(part.localRotation, Quaternion.Slerp(Quaternion.Euler(leap), Quaternion.Euler(cloth), _spread), _air);
            c.Body.localRotation = To(c.Body, new Vector3(9f + 5f * up, 0f, 0f), new Vector3(16f, 0f, 3f * Mathf.Sin(t * 1.7f))); c.ArmL.localRotation = To(c.ArmL, new Vector3(-38f - 26f * up, 0f, -58f), new Vector3(-172f, 0f, 14f)); c.ArmR.localRotation = To(c.ArmR, new Vector3(-52f - 26f * up, 0f, 44f), new Vector3(-172f, 0f, -14f));
            c.LegL.localRotation = To(c.LegL, new Vector3(-46f - 12f * up, 5f, 0f), new Vector3(22f + 8f * Mathf.Sin(t * 2.6f), 5f, 0f)); c.LegR.localRotation = To(c.LegR, new Vector3(18f + 16f * up, -5f, 0f), new Vector3(30f + 8f * Mathf.Sin(t * 2.6f + 1.4f), -5f, 0f));
            var hand = c.ArmR.TransformPoint(new Vector3(.010f, -.335f, .030f)); c.Lamp.SetPositionAndRotation(Vector3.Lerp(hand, c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), _spread), transform.rotation);
        }

        private float _wall; private Vector3 _left;
        private void Free() { if (!_held) return; Courier.ArmR.localPosition = _shoulder; Courier.ArmL.localPosition = _left; Courier.ArmR.localScale = Courier.ArmL.localScale = Vector3.one; if (Cloth != null) Cloth.transform.localPosition = Vector3.zero; _held = false; }

        /// <summary>
        /// Seen through the own eyes the lamp is held where the eyes can see it, and closer when a wall is near. Under the cloth both hands hold
        /// its strings in front of the face. While climbing they stay on the rungs.
        /// </summary>
        public void Hold(Transform eye, bool lamp, float step)
        {
            var c = Courier; var sail = !lamp && Cloth != null && _spread > .3f; var pull = !lamp && !sail && _pulls; if (!lamp && !sail && !pull) { Free(); return; } if (!_held) { _shoulder = c.ArmR.localPosition; _left = c.ArmL.localPosition; _held = true; }
            if (pull)
            {
                if (HandR is { } right) Reach(c.ArmR, eye.TransformPoint(new Vector3(.30f, -.34f, .05f)), right, transform.right); if (HandL is { } left) Reach(c.ArmL, eye.TransformPoint(new Vector3(-.30f, -.34f, .05f)), left, transform.right); else c.ArmL.position = eye.TransformPoint(new Vector3(-.3f, -.9f, -.2f)); return;
            }
            if (sail)
            {
                Cloth.transform.localPosition = new Vector3(0f, -.05f, .34f); foreach (var (arm, side) in new[] { (c.ArmL, -1f), (c.ArmR, 1f) }) { var hand = Cloth.transform.TransformPoint(new Vector3(side * .2f, 1.36f, .12f)); var from = eye.TransformPoint(new Vector3(side * .52f, -.32f, .28f)); var way = hand - from; arm.localScale = new Vector3(1f, way.magnitude / .335f, 1f); arm.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.Cross(way, transform.right), -way)); } // the shoulders stay outside the picture
                return;
            }
            if (Cloth != null) Cloth.transform.localPosition = Vector3.zero; c.ArmL.localPosition = _left; c.ArmR.localScale = c.ArmL.localScale = Vector3.one; _wall = Mathf.Lerp(_wall, Physics.Raycast(eye.position, eye.forward, out var hit, 1.1f) ? 1.1f - hit.distance : 0f, 1f - Mathf.Exp(-10f * step));
            var sway = Mathf.Sin(Time.time * 1.6f) * .004f + Mathf.Abs(Mathf.Sin(c.Steps * 1.571f + Time.time * 5f)) * .006f * Mathf.Clamp01(c.Pace); var at = eye.position + eye.rotation * new Vector3(Mathf.Lerp(.27f, .30f, c.Raise), Mathf.Lerp(-.31f, -.42f, c.Raise) + sway - .10f * _wall, .10f + .06f * c.Raise - .42f * _wall); c.ArmR.SetPositionAndRotation(at, eye.rotation * Quaternion.Euler(Mathf.Lerp(-92f, -131f, c.Raise), -6f, 4f));
            c.Lamp.SetPositionAndRotation(c.ArmR.TransformPoint(new Vector3(.010f, -.335f, .030f)), Quaternion.Euler(0f, eye.eulerAngles.y, 0f) * Quaternion.Euler(sway * 500f, 0f, 0f));
        }

        // One hand over the other, a foot under each.
        private void Climbing(float along, bool slipping)
        {
            var c = Courier; var s = slipping ? 1f : Mathf.Sin(along * 5.2f); c.Body.localPosition = new Vector3(.02f * s, 0f, .10f); c.Body.localRotation = Quaternion.Euler(-6f, 3f * s, 2f * s);
            c.ArmL.localRotation = Quaternion.Euler(-142f - 22f * s, 0f, 8f); c.ArmR.localRotation = Quaternion.Euler(-142f + 22f * s, 0f, -8f); c.LegL.localRotation = Quaternion.Euler(-34f + 24f * s, 6f, 0f); c.LegR.localRotation = Quaternion.Euler(-34f - 24f * s, -6f, 0f);
            c.Lamp.SetPositionAndRotation(c.Basket.position + transform.rotation * new Vector3(.22f, .12f, -.12f), transform.rotation);
        }

        // Against a wall the lantern is so near that every facet of the rock would shade the next one, in sharp triangles.
        private bool _close; private void Close(bool on)
        {
            if (_close == on) return; _close = on; var more = Courier.Flame.GetUniversalAdditionalLightData(); more.usePipelineSettings = !on; Courier.Flame.shadowBias = on ? .5f : .1f; Courier.Flame.shadowNormalBias = .5f; Courier.Flame.shadowNearPlane = on ? .11f : .075f; Courier.Flame.shadowStrength = on ? .4f : 1f; // more bias than this and the lantern's own frame shades everything
        }

        /// <summary>From inside one sees the own hands, the lamp and the cloth; the rest of the body only throws its shadow.</summary>
        public void Hide(bool on)
        {
            if (_skins != null && _hidden == on) return; _hidden = on; if (_skins == null) { _skins = GetComponentsInChildren<Renderer>(true); _casts = System.Array.ConvertAll(_skins, r => r.shadowCastingMode); Courier.Flame.shadowNearPlane = .075f; /* what is nearer than this gets no shade at all, in a square */ foreach (var r in _skins) if (r.transform.IsChildOf(Courier.ArmL) || r.transform.IsChildOf(Courier.ArmR) || r.transform.IsChildOf(Courier.Lamp) || Cloth != null && r.transform.IsChildOf(Cloth.transform)) _own.Add(r); }
            for (var i = 0; i < _skins.Length; i++) _skins[i].shadowCastingMode = on && !_own.Contains(_skins[i]) && _casts[i] != UnityEngine.Rendering.ShadowCastingMode.Off ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : _casts[i]; /* the lantern never shades its own flame */ if (!on) Free();
        }
    }
}
