using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>One piece of a way: walk to a point, or use a rope, a car or a door there.</summary>
    public struct Leg { public string Verb, Target; public P3 To; public int Way; }

    /// <summary>Finds a way through the gorge as it stands now. Automatic players and tests use it.</summary>
    public sealed class GorgeRoute
    {
        private const float Cell = .5f;
        private readonly GorgeGround _ground; private readonly GorgePlace _place; private readonly Func<string, int> _variant; private readonly Func<string, bool> _open; private readonly List<Spot> _doors;
        public GorgeRoute(GorgePlace place, Func<string, int> variant, Func<string, bool> open = null) { _place = place; _variant = variant; _open = open ?? (_ => true); _ground = new GorgeGround(place, variant); _doors = new List<Spot>(place.Kind("door")); }

        // Half a metre of height tells the first steps of a stair from the floor it stands on.
        private static (int, int, int) Key(P3 p) => ((int)MathF.Round(p.x / Cell), (int)MathF.Round(p.y / .5f), (int)MathF.Round(p.z / Cell));
        private sealed class Node { public P3 At; public float Cost; public Node From; public Leg By; public bool Done; }

        public List<Leg> Find(P3 from, P3 to, float reach = 1f) { var all = Flood(from, n => (n - to).Length < reach); if (all.end == null) return null; var legs = new List<Leg>(); for (var n = all.end; n.From != null; n = n.From) legs.Add(n.By); legs.Reverse(); return legs; }

        /// <summary>Every place that can be reached.</summary>
        public List<P3> All(P3 from) { var list = new List<P3>(); foreach (var n in Flood(from, _ => false).seen) list.Add(n.At); return list; }

        private (Node end, IEnumerable<Node> seen) Flood(P3 from, Func<P3, bool> there)
        {
            var seen = new Dictionary<(int, int, int), Node>(); var open = new SortedSet<(float cost, int id)>(); var ids = new List<Node>();
            void Reach(P3 at, float cost, Node by, Leg leg) { var k = Key(at); if (seen.TryGetValue(k, out var n)) { if (n.Done || n.Cost <= cost) return; } else seen[k] = n = new Node(); n.At = at; n.Cost = cost; n.From = by; n.By = leg; ids.Add(n); open.Add((cost, ids.Count - 1)); }
            Reach(from, 0f, null, default);
            while (open.Count > 0)
            {
                var first = open.Min; open.Remove(first); var n = ids[first.id]; if (n.Done) continue; n.Done = true; if (there(n.At)) return (n, seen.Values); var a = n.At;
                for (var i = -1; i <= 1; i++) for (var j = -1; j <= 1; j++)
                {
                    if (i == 0 && j == 0) continue; float x = a.x + i * Cell, z = a.z + j * Cell; if (!_ground.Stand((a.x + x) / 2f, a.y, (a.z + z) / 2f, out var half) || !_ground.Stand(x, half, z, out var y)) continue;
                    var at = new P3(x, y, z); Reach(at, n.Cost + (at - a).Length / GorgeWalk.Pace, n, new Leg { Verb = "walk", To = at });
                }
                foreach (var c in _place.Climbs)
                {
                    if (!_ground.There(c.Shift, c.Variant) || c.Gate != null && !_open(c.Id)) continue; var rope = c.Kind == "rope";
                    if ((a - c.Foot).Length < 1f) Reach(c.Head, n.Cost + 3f + c.Tall * (rope ? 2f : 1.2f), n, new Leg { Verb = "climb", Target = c.Id, To = c.Head, Way = 1 });
                    if ((a - c.Head).Length < 1f) Reach(c.Foot, n.Cost + 3f + c.Tall * .7f, n, new Leg { Verb = "climb", Target = c.Id, To = c.Foot, Way = -1 });
                }
                foreach (var c in _place.Cars) if ((c.Grip == null || _place.Grip(c.Grip).On == c.Id) && (!c.Opened && c.Gate == null || _open(c.Id))) for (var i = 0; i < c.Stops.Length; i++) if ((a - c.Stops[i]).Length < 1f) for (var j = 0; j < c.Stops.Length; j++) if (j != i) Reach(c.Stops[j], n.Cost + 14f + (c.Stops[j] - c.Stops[i]).Length / c.Speed, n, new Leg { Verb = c.Grip == null ? "ride" : "crank", Target = c.Id, To = c.Stops[j], Way = j });
                foreach (var d in _doors) if ((a - d.At).Length < 1f) { var o = _place.Spot("door" + GorgeMap.DoorTo(int.Parse(d.Data), _variant("doors"))); Reach(o.At, n.Cost + 2f, n, new Leg { Verb = "pass", Target = d.Id, To = o.At }); }
            }
            return (null, seen.Values);
        }
    }
}
