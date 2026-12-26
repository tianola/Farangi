using System;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    [Serializable] public struct Walker { public Transform Body; public Vector3 From, To; public float Pace, Rest, Phase; public bool Late; }

    /// <summary>
    /// The people of the town who have no part in the rules: they go up and down their floor, stand a while, and stop to look
    /// at whoever comes close. Where they are follows from the clock, so on a shared farm they are in the same place for all, unless one of them has stopped to look at you.
    /// </summary>
    public sealed class GorgeCrowd : MonoBehaviour
    {
        public Walker[] Walkers = new Walker[0]; public Transform Eye; private float[] _held, _yaw; private const float Reach = 75f, Close = 2.6f;

        private GorgeCastBody[] _people; private string[] _names;
        // by the door of the far left house, the one with a single lamp that her notes speak of
        private static readonly Vector3 ArgyroAt = new Vector3(-14.3f, -12f, 42.6f);

        /// <summary>Those of the town who are near and out of doors, as of the last frame: for whatever in the world bends, rises or turns around them.</summary>
        public readonly System.Collections.Generic.List<(Vector3 at, float radius, Vector3 velocity)> Here = new System.Collections.Generic.List<(Vector3, float, Vector3)>();
        private const float Wide = .38f;

        /// <summary>Gives those who have names their own bodies, in the place of the paper figures the scene was made with.</summary>
        private void Cast()
        {
            var people = new System.Collections.Generic.List<GorgeCastBody>(); var names = new System.Collections.Generic.List<string>();
            Material like = null;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var who in CastPerson.Who)
                {
                    if (t.name != "Back " + who) continue; if (like == null) like = GorgeCastBody.Cloth(t.gameObject);
                    var body = GorgeCastBody.Make(who, GorgeCastBody.Cloth(t.gameObject)); if (body == null) continue;
                    body.transform.SetParent(t, false); foreach (Transform child in t) if (child.name.StartsWith("Paper")) child.gameObject.SetActive(false);
                    people.Add(body); names.Add(who);
                }
            var argyro = like != null ? GorgeCastBody.Make("argyro", like) : null;
            if (argyro != null) { argyro.transform.SetParent(transform, false); argyro.transform.SetPositionAndRotation(ArgyroAt, Quaternion.Euler(0f, 180f, 0f)); people.Add(argyro); names.Add("argyro"); }
            _people = people.ToArray(); _names = names.ToArray();
        }

        /// <summary>Moves everyone to where the clock puts them.</summary>
        public void Show(float clock, float seconds, float step, Vector3 player)
        {
            if (_held == null) { _held = new float[Walkers.Length]; _yaw = new float[Walkers.Length]; } var hour = clock / 60f;
            if (_people == null) Cast();
            Here.Clear();
            for (var i = 0; i < _people.Length; i++) if (_people[i].gameObject.activeInHierarchy && (Eye == null || (_people[i].transform.position - Eye.position).sqrMagnitude < Reach * Reach)) { _people[i].ShowPerson(_names[i], player, CastPerson.TenOClock(clock), step); Here.Add((_people[i].transform.position, Wide, Vector3.zero)); }
            for (var i = 0; i < Walkers.Length; i++)
            {
                var w = Walkers[i]; var out_ = w.Late ? hour >= 17f || hour < 5f : hour >= 6.5f && hour < 21.5f; var near = Eye == null || (w.Body.position - Eye.position).sqrMagnitude < Reach * Reach || !w.Body.gameObject.activeSelf && (w.From - Eye.position).sqrMagnitude < Reach * Reach;
                if (w.Body.gameObject.activeSelf != (out_ && near)) w.Body.gameObject.SetActive(out_ && near); if (!out_ || !near) continue;
                var before = w.Body.position;
                var toPlayer = player - w.Body.position; var meets = toPlayer.sqrMagnitude < Close * Close && Mathf.Abs(toPlayer.y) < 1.5f; if (meets) _held[i] += step;
                var at = Where(w, seconds - _held[i], out var way, out var walks); var yaw = meets ? Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg : Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; if (meets) at = w.Body.position;
                _yaw[i] = Mathf.LerpAngle(_yaw[i], yaw, 1f - Mathf.Exp(-(meets ? 7f : 4f) * step)); var sway = walks && !meets ? Mathf.Sin((seconds + w.Phase) * w.Pace * 6.5f) : 0f; w.Body.SetPositionAndRotation(new Vector3(at.x, w.From.y + Mathf.Abs(sway) * .035f, at.z), Quaternion.Euler(0f, _yaw[i], sway * 3.2f));
                var moved = w.Body.position - before; // a jump means they have just come out, not that they ran
                Here.Add((w.Body.position, Wide, step > 0f && moved.sqrMagnitude < 1f ? moved / step : Vector3.zero));
            }
        }

        /// <summary>Where someone is at a moment: there, a rest, back, a rest.</summary>
        public static Vector3 Where(Walker w, float seconds, out Vector3 way, out bool walks)
        {
            var d = w.To - w.From; var go = d.magnitude / w.Pace; var t = Mathf.Repeat(seconds + w.Phase, 2f * (go + w.Rest)); var back = t >= go + w.Rest; if (back) t -= go + w.Rest; walks = t < go; way = back ? -d : d; if (!walks) way = Vector3.Cross(way, Vector3.up); var k = Mathf.Clamp01(t / go); return back ? w.To - d * k : w.From + d * k;
        }
    }
}
