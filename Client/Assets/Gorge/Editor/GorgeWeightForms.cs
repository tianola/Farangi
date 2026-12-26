using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>A weight on a rope, sandbags from the theatre, the wheel above and the line that lets a bag go. The rope is one metre long and is drawn as long as it hangs.</summary>
    internal static class GorgeWeightForms
    {
        private static void Sack(Pile p, Vector3 at, float turn, float size = 1f) { var q = Quaternion.Euler(0f, turn, 0f); p.Lump("canvas", at + Vector3.up * .13f * size, new Vector3(.52f, .26f, .34f) * size, .16f, .08f, 12, 0, turn * .01f); foreach (var s in new[] { -1f, 1f }) p.Lump("canvas", at + q * new Vector3(s * .24f * size, .17f * size, 0f), Vector3.one * .1f * size, .2f, 0f, 7); }

        public static IEnumerable<(string id, Pile pile)> All()
        {
            var no = Quaternion.identity; var weight = new Pile(); weight.Box("iron", new Vector3(0f, .04f, 0f), no, new Vector3(.62f, .08f, .44f), 0f); foreach (var x in new[] { -.28f, .28f }) weight.Beam("iron", new Vector3(x, .05f, 0f), new Vector3(0f, .64f, 0f), .035f, .035f, 0f); foreach (var x in new[] { -.13f, .13f }) weight.Box("iron", new Vector3(x, .13f, 0f), no, new Vector3(.2f, .1f, .3f), 0f, .012f); yield return ("lift/weight", weight);
            var bag = new Pile(); Sack(bag, new Vector3(0f, .18f, 0f), 12f); yield return ("lift/bag", bag);
            var rope = new Pile(); rope.Tube("rope", new[] { Vector3.zero, Vector3.up }, _ => .022f, 6, 0f, 0f); yield return ("lift/rope", rope);
            var wheel = new Pile(); wheel.Beam("wood#trim", new Vector3(-1.9f, .16f, 0f), new Vector3(.5f, .16f, 0f), .16f, .16f, .2f); wheel.Tube("iron", new[] { new Vector3(-.03f, 0f, -.05f), new Vector3(-.03f, 0f, .05f) }, _ => .16f, 14, 0f, 0f); wheel.Tube("iron", new[] { new Vector3(-1.5f, 0f, -.05f), new Vector3(-1.5f, 0f, .05f) }, _ => .16f, 14, 0f, 0f); wheel.Tube("rope", new[] { new Vector3(-1.5f, .14f, 0f), new Vector3(0f, .14f, 0f) }, _ => .022f, 6, 0f, 0f); yield return ("lift/wheel", wheel);
            var pile = new Pile(); foreach (var (x, y, z, turn) in new[] { (-.3f, 0f, -.35f, 8f), (.28f, 0f, -.4f, -14f), (0f, 0f, -.7f, 24f), (0f, .24f, -.42f, 4f), (.1f, .46f, -.5f, -20f) }) Sack(pile, new Vector3(x, y, z), turn); yield return ("lift/pile", pile);
            var line = new Pile(); line.Beam("wood#trim", new Vector3(0f, 0f, .3f), new Vector3(0f, 1.5f, .3f), .1f, .1f, .1f); line.Beam("iron", new Vector3(-.16f, 1.12f, .23f), new Vector3(.16f, 1.12f, .23f), .035f, .035f, 0f); line.Tube("rope", new[] { new Vector3(0f, 1.46f, .22f), new Vector3(.05f, 1.2f, .2f), new Vector3(-.04f, .9f, .2f), new Vector3(.02f, .62f, .21f) }, _ => .018f, 6, 0f, 0f); foreach (var y in new[] { 1.1f, 1.02f, .94f }) line.Tube("rope", new[] { new Vector3(-.09f, y, .21f), new Vector3(.09f, y + .05f, .21f) }, _ => .02f, 6, 0f, 0f); yield return ("lift/line", line);
        }
    }
}
