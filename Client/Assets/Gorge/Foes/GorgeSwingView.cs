using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>The tool in two hands. Its head is where the rules have it, a little behind the hand, and it stops for a moment where it meets a body. Only the picture stops.</summary>
    public sealed class GorgeSwingView
    {
        private const float Long = 1.42f, Behind = .24f, Apart = .34f, Contact = .06f, Plain = .32f;
        private sealed class Held { public Transform Tool; public Vector3 Head, Grip, Lead = Vector3.down; public float Up, Stop, Swing; }
        private readonly GorgeLook _look; private readonly Dictionary<string, Held> _held = new Dictionary<string, Held>(); public GorgeSwingView(GorgeLook look) { _look = look; }

        /// <summary>Moves the tool of one player. False when nothing is held up. The hands are measured from the feet; twist is how far the shoulders turn with it.</summary>
        public bool Pose(GorgeGame game, string key, Body b, float part, float step, out Vector3 right, out Vector3 left, out float twist)
        {
            right = left = default; twist = 0f; var plain = !b.holds && b.swing > 0f && b.mode == Mode.Walk; var on = b.holds || plain; if (!_held.TryGetValue(key, out var t)) { if (!on) return false; _held[key] = t = new Held { Head = Point(.4f, -.7f), Grip = new Vector3(.1f, .9f, .3f) }; if (_look.Copy("tool/hoe") is { } o) t.Tool = o.transform; }
            t.Up = Mathf.MoveTowards(t.Up, on ? 1f : 0f, step * 6f); if (t.Up <= 0f) { if (t.Tool != null && t.Tool.gameObject.activeSelf) t.Tool.gameObject.SetActive(false); t.Swing = b.swing; return false; } if (t.Tool != null && !t.Tool.gameObject.activeSelf) t.Tool.gameObject.SetActive(true);
            if (b.swing > t.Swing + .02f && Meets(game, key, b)) t.Stop = Contact; t.Swing = b.swing;
            if (t.Stop > 0f) t.Stop -= step;
            else
            {
                Vector2 head = new Vector2(.45f, -.75f), hand = new Vector2(.3f, -.5f), lead = Vector2.down;
                if (b.holds) { var ahead = Mathf.Clamp01(part) * GorgeGame.Tick; head = Vector2.ClampMagnitude(new Vector2(b.arm.x + b.arm.vx * ahead, b.arm.y + b.arm.vy * ahead), 1.15f); hand = new Vector2(b.arm.px, b.arm.py); lead = new Vector2(b.arm.vx, b.arm.vy); }
                else if (plain) { var k = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(b.swing / Plain)); head = Vector2.Lerp(new Vector2(.35f, .3f), new Vector2(-.95f, -.45f), k); hand = head * .7f; lead = new Vector2(-1f, -.5f); }
                var near = 1f - Mathf.Exp(-45f * step); t.Head = Vector3.Lerp(t.Head, Point(head.x, head.y), near); t.Grip = Vector3.Lerp(t.Grip, new Vector3(.04f + hand.x * .26f, 1.0f + hand.y * .24f, .36f), near); if (lead.sqrMagnitude > 1f) t.Lead = Vector3.Slerp(t.Lead, new Vector3(lead.x, lead.y, 0f).normalized, near * .5f);
            }
            var way = (t.Head - t.Grip).normalized; left = t.Grip; right = t.Grip + way * Apart; twist = Mathf.Clamp(t.Head.x, -1f, 1f) * t.Up; return true;
        }

        /// <summary>After the body has been put where it stands.</summary>
        public void Place(string key, Transform body)
        {
            if (!_held.TryGetValue(key, out var t) || t.Tool == null || t.Up <= 0f) return; var way = t.Head - t.Grip; var far = way.magnitude; way /= Mathf.Max(.01f, far); var from = t.Grip - way * Behind;
            t.Tool.SetPositionAndRotation(body.TransformPoint(from), body.rotation * Quaternion.LookRotation(way, Mathf.Abs(Vector3.Dot(way, t.Lead)) > .97f ? Vector3.up : -t.Lead)); t.Tool.localScale = new Vector3(1f, 1f, Mathf.Clamp((far + Behind) / Long, .75f, 1.2f) * t.Up);
        }

        // The head goes round the body on an arc: far in front in the middle, beside or above the shoulder at the ends.
        private static Vector3 Point(float x, float y) => new Vector3(x * .95f, 1.05f + y * .85f, .30f + 1.0f * Mathf.Sqrt(Mathf.Max(0f, 1f - .85f * Mathf.Min(1f, x * x + y * y))));
        private static bool Meets(GorgeGame game, string key, Body b) { var f = GorgeSwingHand.Closest(game, key, b, 3f); return f != null && f.time < .1f && (f.act == "hurt" || f.act == "open"); }

        public void Clear() { foreach (var t in _held.Values) if (t.Tool != null) Object.Destroy(t.Tool.gameObject); _held.Clear(); }
    }
}
