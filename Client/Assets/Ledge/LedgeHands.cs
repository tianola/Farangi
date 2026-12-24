using System;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    public enum LedgeItem { None, Log, Pan, Briki, Cup, Lantern, Glasses, Paper }

    // The right hand and whatever it carries, in front of the eyes.
    public sealed class LedgeHands : MonoBehaviour
    {
        [Serializable] public struct Hold { public LedgeItem Item; public Vector3 At, Turn, HandAt, HandTurn; public bool Open; }

        // At and Turn: the thing before the camera. HandAt: where on the thing the hand is. HandTurn: the hand, as the camera sees it.
        public static readonly Hold[] Holds =
        {
            new Hold { Item = LedgeItem.Log, At = new Vector3(.12f, -.27f, .56f), Turn = new Vector3(0f, 16f, 4f), HandAt = new Vector3(.06f, 0f, 0f), HandTurn = new Vector3(24f, 172f, 0f), Open = true },
            new Hold { Item = LedgeItem.Pan, At = new Vector3(.00f, -.30f, .57f), Turn = new Vector3(0f, 262f, 0f), HandAt = new Vector3(0f, .030f, -.215f), HandTurn = new Vector3(30f, 168f, 180f) },
            new Hold { Item = LedgeItem.Briki, At = new Vector3(.02f, -.215f, .43f), Turn = new Vector3(0f, 160f, 0f), HandAt = new Vector3(-.155f, .106f, 0f), HandTurn = new Vector3(30f, 163f, 180f) },
            new Hold { Item = LedgeItem.Cup, At = new Vector3(.11f, -.19f, .40f), Turn = new Vector3(0f, 65f, 0f), HandAt = new Vector3(.0f, .012f, -.034f), HandTurn = new Vector3(34f, 158f, 262f), Open = true },
            new Hold { Item = LedgeItem.Lantern, At = new Vector3(.24f, -.42f, .52f), Turn = new Vector3(0f, 10f, 0f), HandAt = new Vector3(0f, .318f, 0f), HandTurn = new Vector3(16f, 170f, 180f) },
            new Hold { Item = LedgeItem.Glasses, At = new Vector3(.15f, -.18f, .38f), Turn = new Vector3(-8f, 185f, 0f), HandAt = new Vector3(-.055f, .0f, .03f), HandTurn = new Vector3(20f, 168f, 270f), Open = true }
        };

        public Transform Grip, OpenHand; public LedgeItem Item { get; private set; } public Transform Thing { get; private set; }
        public float Raise; private Transform home; private Vector3 fromAt, homeAt, homeSize; private Quaternion fromTurn, homeTurn; private float reach = 1f, sway, lift; private Hold hold; private Action landed; private Vector3 toAt; private Quaternion toTurn; private Transform flying; private float flight = 1f; private Vector3 lag;

        public static Hold Of(LedgeItem item) { foreach (var h in Holds) if (h.Item == item) return h; return default; }
        public bool Busy => reach < 1f || flight < 1f;

        public void Take(LedgeItem item, Transform thing)
        {
            Item = item; Thing = thing; hold = Of(item); home = thing.parent; homeAt = thing.position; homeTurn = thing.rotation; fromAt = homeAt; fromTurn = homeTurn; thing.SetParent(transform, true); reach = 0f;
            Grip.gameObject.SetActive(!hold.Open); OpenHand.gameObject.SetActive(hold.Open);
        }

        // Sets the thing down somewhere; with no place given it goes back where it was found.
        public void Put(Vector3? at = null, Quaternion? turn = null, Action then = null)
        {
            if (Thing == null) return; flying = Thing; fromAt = Thing.position; fromTurn = Thing.rotation; toAt = at ?? homeAt; toTurn = turn ?? homeTurn; flying.SetParent(home, true); flight = 0f; landed = then; Thing = null; Item = LedgeItem.None;
        }

        public void Gone() { if (Thing != null) Thing.gameObject.SetActive(false); Thing = null; Item = LedgeItem.None; }

        public void Tick(Vector2 look, float walking)
        {
            var d = Time.deltaTime; sway += d * walking * 7f; lag = Vector3.Lerp(lag, new Vector3(-look.x, look.y, 0f) * .0016f, 1f - Mathf.Exp(-d * 8f)); lag = Vector3.ClampMagnitude(lag, .03f);
            if (flight < 1f && flying != null)
            {
                flight = Mathf.Min(1f, flight + d * 3.2f); var e = Mathf.SmoothStep(0f, 1f, flight); flying.SetPositionAndRotation(Vector3.Lerp(fromAt, toAt, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * .05f), Quaternion.Slerp(fromTurn, toTurn, e)); if (flight >= 1f) { flying = null; var then = landed; landed = null; then?.Invoke(); }
            }
            var shown = Thing != null ? 1f : 0f; lift = Mathf.MoveTowards(lift, shown, d * 4f); if (lift <= 0f) { Grip.gameObject.SetActive(false); OpenHand.gameObject.SetActive(false); return; }
            if (Thing == null) { foreach (var h in new[] { Grip, OpenHand }) h.localPosition += Vector3.down * (d * 1.6f); return; }
            reach = Mathf.Min(1f, reach + d * 3f); var k = Mathf.SmoothStep(0f, 1f, reach); var at = hold.At + lag + new Vector3(Mathf.Sin(sway) * .006f, -Mathf.Abs(Mathf.Cos(sway)) * .008f, 0f) * Mathf.Min(1f, walking) + new Vector3(0f, Mathf.Sin(Time.time * 1.3f) * .0022f, 0f); at += new Vector3(-.10f, .34f, .02f) * Mathf.SmoothStep(0f, 1f, Raise);
            var level = Item == LedgeItem.Glasses ? transform.rotation : transform.rotation * Quaternion.Inverse(Quaternion.Euler(transform.eulerAngles.x, 0f, 0f)); var turn = level * Quaternion.Euler(hold.Turn);
            Thing.position = Vector3.Lerp(fromAt, transform.TransformPoint(at), k); Thing.rotation = Quaternion.Slerp(fromTurn, turn, k);
            var hand = hold.Open ? OpenHand : Grip; hand.position = Thing.position + Thing.rotation * hold.HandAt + transform.TransformDirection(new Vector3(.05f, -.22f, -.10f)) * (1f - k); hand.rotation = level * Quaternion.Euler(hold.HandTurn);
        }
    }
}
