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

        private GorgeCastBody[] _people; private string[] _names; private bool[] _seen; private float[] _since, _felt; private bool _first = true;
        // by the door of the far left house, the one with a single lamp that her notes speak of
        private static readonly Vector3 ArgyroAt = new Vector3(-14.3f, -12f, 42.6f);

        /// <summary>Those of the town who are near and out of doors, as of the last frame: for whatever in the world bends, rises or turns around them.</summary>
        public readonly System.Collections.Generic.List<(Vector3 at, float radius, Vector3 velocity)> Here = new System.Collections.Generic.List<(Vector3, float, Vector3)>();
        private const float Wide = .38f;

        // What the town tells the world, all as of the last frame. Weight: 1 is a grown person; a mouth breathes out along its direction.
        public readonly System.Collections.Generic.List<(Vector3 at, string ground, float weight, int who)> Trod = new System.Collections.Generic.List<(Vector3, string, float, int)>();
        public readonly System.Collections.Generic.List<(Vector3 at, float weight, int who)> Rustled = new System.Collections.Generic.List<(Vector3, float, int)>();
        public readonly System.Collections.Generic.List<(Vector3 mouth, Vector3 way)> Breathed = new System.Collections.Generic.List<(Vector3, Vector3)>();
        /// <summary>A neighbour has just come back and stands there from this frame, unfolding.</summary>
        public event Action<string, Vector3> Returned;

        /// <summary>What happened and spreads, as the town hears it.</summary>
        public readonly GorgeMagic Heard = new GorgeMagic(16);
        public GorgeWindDay Day; public Func<Vector3, string> Ground;

        // Somebody who has no rules of their own stands where the town says: the keeper moves to the big table at ten.
        private static readonly (string who, Vector3 at, float yaw)[] Stands =
        {
            ("argyro", ArgyroAt, 180f), ("keeper", new Vector3(-13f, -16f, 2.65f), 0f), ("lender", new Vector3(-22.7f, -16f, 7.4f), 90f),
            ("carrier", new Vector3(-12.8f, -34f, 3.2f), 45f), ("daughter", new Vector3(-20f, -16f, 2.65f), 0f)
        };
        private static readonly Vector3 KeeperTable = new Vector3(-11f, -16f, 9.2f);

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
            if (like != null)
                foreach (var (who, at, yaw) in Stands)
                {
                    var body = GorgeCastBody.Make(who, like); if (body == null) continue;
                    body.transform.SetParent(transform, false); body.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); people.Add(body); names.Add(who);
                }
            _people = people.ToArray(); _names = names.ToArray(); var n = _people.Length; _seen = new bool[n]; _since = new float[n]; _felt = new float[n];
            var view = new GameObject("Town hears").AddComponent<GorgeCrowdView>(); view.Crowd = this;
            var look = FindAnyObjectByType<GorgeLook>(); if (look != null) { view.transform.SetParent(look.transform, false); look.Add(view); }
        }

        // The strongest of what is on its way past this figure, and where it came from as the figure sees it.
        private CastFelt Feels(Transform body, float clock)
        {
            var felt = default(CastFelt); var here = body.position + Vector3.up; var point = new P3(here.x, here.y, here.z);
            for (var i = 0; i < Heard.Ripples.Count; i++)
            {
                var r = Heard.Ripples[i]; var much = r.Felt(point, clock); if (much <= felt.Strength) continue;
                var from = body.InverseTransformPoint(new Vector3(r.At.x, r.At.y, r.At.z));
                felt = new CastFelt { Matter = r.Matter, Strength = much, From = new System.Numerics.Vector3(from.x, from.y, from.z) };
            }
            return felt;
        }

        private void People(float clock, float seconds, float step, Vector3 player)
        {
            var ten = CastPerson.TenOClock(clock); var night = clock % 1440f >= CastPerson.TenFrom || clock % 1440f < 300f;
            var air = seconds % 3600f; // the whole town breathes on the farm's clock
            Heard.Ripples.Step(clock);
            for (var i = 0; i < _people.Length; i++)
            {
                var body = _people[i]; var who = _names[i];
                if (who == "keeper") { var stand = Stands[1]; body.transform.SetPositionAndRotation(night ? KeeperTable : stand.at, Quaternion.Euler(0f, night ? 180f : stand.yaw, 0f)); }
                var there = body.gameObject.activeInHierarchy;
                if (there && !_seen[i] && !_first && CastPerson.Returns(who)) { _since[i] = 0f; Returned?.Invoke(who, body.transform.position); Rustled.Add((body.transform.position, 1f, i)); }
                else _since[i] = _first ? 100f : _since[i] + step;
                _seen[i] = there;
                var at = body.transform.position;
                if (!there || Eye != null && (at - Eye.position).sqrMagnitude >= Reach * Reach) continue;
                var felt = Feels(body.transform, clock);
                if (felt.Strength > .2f && _felt[i] <= .2f) Rustled.Add((at + Vector3.up, felt.Strength, i));
                _felt[i] = felt.Strength;
                var w = GorgeWind.At(new P3(at.x, at.y + 1.2f, at.z), clock, Day);
                body.ShowPerson(who, player, ten, step, air, felt, _since[i], new Vector3(w.x, w.y, w.z));
                Here.Add((at, Wide, Vector3.zero));
                if (CastPerson.Exhales(air, step, who)) Breathed.Add((body.Mouth(), body.transform.forward));
            }
            _first = false;
        }

        /// <summary>Moves everyone to where the clock puts them.</summary>
        public void Show(float clock, float seconds, float step, Vector3 player)
        {
            if (_held == null) { _held = new float[Walkers.Length]; _yaw = new float[Walkers.Length]; } var hour = clock / 60f;
            if (_people == null) Cast();
            Here.Clear(); Trod.Clear(); Rustled.Clear(); Breathed.Clear();
            People(clock, seconds, step, player);
            var exhale = CastPerson.Exhales(seconds % 3600f, step);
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
                var size = w.Body.localScale.x;
                if (walks && !meets && step > 0f && sway * Mathf.Sin((seconds - step + w.Phase) * w.Pace * 6.5f) < 0f) Trod.Add((w.Body.position, Ground?.Invoke(w.Body.position), size, _people.Length + i)); // a foot lands each time the sway crosses over
                if (exhale) Breathed.Add((w.Body.position + Vector3.up * (1.52f * size) + w.Body.forward * .12f, w.Body.forward));
            }
        }

        /// <summary>Where someone is at a moment: there, a rest, back, a rest.</summary>
        public static Vector3 Where(Walker w, float seconds, out Vector3 way, out bool walks)
        {
            var d = w.To - w.From; var go = d.magnitude / w.Pace; var t = Mathf.Repeat(seconds + w.Phase, 2f * (go + w.Rest)); var back = t >= go + w.Rest; if (back) t -= go + w.Rest; walks = t < go; way = back ? -d : d; if (!walks) way = Vector3.Cross(way, Vector3.up); var k = Mathf.Clamp01(t / go); return back ? w.To - d * k : w.From + d * k;
        }
    }
}
