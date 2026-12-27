using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What is held up to strike. The handle begins at zero and runs along +z, and the edge hangs down from its end.</summary>
    internal static class GorgeFightForms
    {
        public static IEnumerable<(string id, Pile pile)> All()
        {
            var hoe = new Pile(); hoe.Beam("wood#trim", Vector3.zero, Vector3.forward * 1.44f, .036f, .036f, .05f); hoe.Beam("rope", Vector3.forward * .14f, Vector3.forward * .34f, .044f, .044f, 0f);
            hoe.Box("iron", new Vector3(0f, 0f, 1.40f), Quaternion.identity, new Vector3(.058f, .062f, .085f), 0f); hoe.Beam("iron", new Vector3(0f, -.02f, 1.42f), new Vector3(0f, -.10f, 1.40f), .034f, .026f, 0f); hoe.Box("iron", new Vector3(0f, -.17f, 1.375f), Quaternion.Euler(10f, 0f, 0f), new Vector3(.17f, .17f, .014f), .02f); yield return ("tool/hoe", hoe);
            foreach (var form in Porter()) yield return form; foreach (var form in Giant()) yield return form;
        }

        // The cage stands on the ground under its porter, so that its top is where the rules let somebody sit. Its things come one by one.
        private static IEnumerable<(string id, Pile pile)> Porter()
        {
            var no = Quaternion.identity; const float low = .78f, top = 2.16f, wide = .58f, near = -.18f, far = -.92f; var cage = new Pile();
            foreach (var x in new[] { -wide, wide }) foreach (var z in new[] { near, far }) cage.Beam("wood#trim", new Vector3(x, low - .06f, z), new Vector3(x * 1.04f, top, z), .06f, .06f, .1f);
            foreach (var y in new[] { low, 1.46f, top }) { foreach (var z in new[] { near, far }) cage.Beam("wood", new Vector3(-wide, y, z), new Vector3(wide, y, z), .05f, .045f, .1f); foreach (var x in new[] { -wide, wide }) cage.Beam("wood", new Vector3(x, y, near), new Vector3(x, y, far), .05f, .045f, .1f); }
            for (var i = 0; i < 6; i++) { var x = -wide + .1f + i * .192f; cage.Beam("wicker", new Vector3(x, low, far), new Vector3(x + .02f, top, far), .02f, .02f, 0f); cage.Beam("wood", new Vector3(x, low, near), new Vector3(x, low, far), .15f, .025f, .1f); cage.Beam("wood", new Vector3(x, top, near), new Vector3(x, top, far), .16f, .03f, .1f); }
            foreach (var x in new[] { -wide, wide }) for (var i = 1; i < 4; i++) { var z = Mathf.Lerp(near, far, i / 4f); cage.Beam("wicker", new Vector3(x, low, z), new Vector3(x, top, z), .02f, .02f, 0f); }
            foreach (var x in new[] { -.2f, .2f }) cage.Rope(new Vector3(x, 1.5f, near), new Vector3(x * .9f, 1.02f, .16f), .05f, .028f); cage.Rope(new Vector3(-wide, 1.9f, near), new Vector3(-.5f, 1.2f, -.1f), .02f, .012f); cage.Box("paper", new Vector3(-.5f, 1.14f, -.1f), Quaternion.Euler(0f, 12f, 8f), new Vector3(.09f, .13f, .004f), 0f, 0f); yield return ("foe/cage", cage);
            var a = new Pile(); a.Box("wood#dark", new Vector3(-.24f, low + .18f, -.6f), Quaternion.Euler(0f, 8f, 0f), new Vector3(.56f, .32f, .36f), .1f); foreach (var x in new[] { -.4f, -.08f }) a.Box("iron", new Vector3(x, low + .18f, -.6f), Quaternion.Euler(0f, 8f, 0f), new Vector3(.03f, .33f, .37f), 0f, 0f); yield return ("foe/load0", a);
            var b = new Pile(); b.Lump("sack", new Vector3(.3f, low + .24f, -.52f), new Vector3(.46f, .5f, .44f), .14f, .05f, 12); b.Lump("sack", new Vector3(.3f, low + .52f, -.52f), Vector3.one * .13f, .2f, 0f, 7); yield return ("foe/load1", b);
            var c = new Pile(); foreach (var x in new[] { -.42f, -.1f }) { c.Beam("wood", new Vector3(x, 1.5f, -.4f), new Vector3(x, 2.08f, -.46f), .035f, .035f, .05f); c.Beam("wood", new Vector3(x, 1.5f, -.72f), new Vector3(x, 1.8f, -.7f), .035f, .035f, .05f); } c.Box("wicker", new Vector3(-.26f, 1.79f, -.57f), no, new Vector3(.36f, .03f, .34f), 0f); foreach (var y in new[] { 1.92f, 2.02f }) c.Beam("wood", new Vector3(-.42f, y, -.44f), new Vector3(-.1f, y, -.44f), .05f, .02f, 0f); yield return ("foe/load2", c);
            var d = new Pile(); d.Tube("brass", new[] { new Vector3(.3f, 1.5f, -.5f), new Vector3(.3f, 1.56f, -.52f), new Vector3(.3f, 1.72f, -.56f), new Vector3(.3f, 1.9f, -.66f), new Vector3(.3f, 1.98f, -.76f) }, t => .03f + .15f * t * t, 12, 0f, 0f); d.Box("wood#dark", new Vector3(.3f, 1.53f, -.5f), no, new Vector3(.3f, .1f, .3f), 0f); yield return ("foe/load3", d);
            // what nobody clears away once he lies somewhere
            var heap = new Pile(); foreach (var (x, z, turn, size) in new[] { (-.7f, .3f, 14f, .5f), (.55f, .62f, -32f, .42f), (.2f, -.75f, 58f, .56f) }) { heap.Box("wood", new Vector3(x, size * .36f, z), Quaternion.Euler(0f, turn, 4f), new Vector3(size, size * .7f, size * .8f), .3f); heap.Beam("wood#trim", new Vector3(x - size * .5f, size * .74f, z), new Vector3(x + size * .5f, size * .72f, z + .1f), .06f, .03f, .2f); }
            heap.Lump("sack", new Vector3(-.25f, .16f, -.1f), new Vector3(.62f, .34f, .46f), .16f, .1f, 12); foreach (var (x, z) in new[] { (.9f, -.2f), (1.02f, .02f) }) heap.Beam("wood", new Vector3(x, .03f, z), new Vector3(x - .3f, .56f, z + .1f), .035f, .035f, .1f); heap.Rope(new Vector3(-.9f, .05f, -.6f), new Vector3(.3f, .06f, -.2f), .02f, .02f); yield return ("foe/heap", heap);
            // a loop that lies around a waist or a wrist, one metre across
            var loop = new Pile(); var ring = new Vector3[17]; for (var i = 0; i < ring.Length; i++) { var w = i * Mathf.PI / 8f; ring[i] = new Vector3(Mathf.Sin(w) * .5f, 0f, Mathf.Cos(w) * .5f); } loop.Tube("rope", ring, _ => .05f, 6, 0f, 0f); yield return ("foe/loop", loop);
        }

        // Loudspeakers and scaffolding. Every limb begins at zero and runs one metre along +z; the chest has its middle at zero and looks along +z.
        private static IEnumerable<(string id, Pile pile)> Giant()
        {
            var no = Quaternion.identity; var limb = new Pile(); foreach (var (x, y) in new[] { (-.13f, -.08f), (.13f, -.08f), (0f, .14f) }) limb.Tube("iron", new[] { new Vector3(x, y, .02f), new Vector3(x, y, .98f) }, _ => .035f, 7, 0f, .1f); foreach (var z in new[] { .2f, .5f, .8f }) { limb.Beam("iron", new Vector3(-.13f, -.08f, z), new Vector3(0f, .14f, z + .06f), .03f, .03f, 0f); limb.Beam("iron", new Vector3(.13f, -.08f, z), new Vector3(0f, .14f, z - .06f), .03f, .03f, 0f); }
            limb.Rope(new Vector3(.05f, .17f, .02f), new Vector3(-.03f, .17f, .98f), .07f, .022f, "dark"); yield return ("giant/limb", limb);
            var fist = new Pile(); fist.Box("wood#dark", new Vector3(0f, 0f, .06f), no, new Vector3(.72f, .6f, .62f), .1f, .03f); foreach (var x in new[] { -.26f, -.09f, .09f, .26f }) fist.Box("iron", new Vector3(x, -.02f, .42f), no, new Vector3(.14f, .5f, .16f), 0f, .02f); fist.Box("iron", new Vector3(-.42f, .02f, .16f), Quaternion.Euler(0f, 20f, 0f), new Vector3(.14f, .2f, .42f), 0f, .02f); yield return ("giant/fist", fist);
            var chest = new Pile(); chest.Box("wood#dark", Vector3.zero, no, new Vector3(1.7f, 1.5f, .95f), .1f, .03f); foreach (var x in new[] { -.86f, .86f }) foreach (var y in new[] { -.74f, .74f }) chest.Beam("iron", new Vector3(x, y, -.48f), new Vector3(x, y, .5f), .07f, .07f, 0f);
            void Cone(Pile p, Vector3 at, float r, string mat) { p.Tube("iron", new[] { at, at + Vector3.forward * .05f }, _ => r * 1.12f, 20, 0f, 0f); p.Tube(mat, new[] { at + Vector3.forward * .07f, at - Vector3.forward * .02f }, t => Mathf.Lerp(r, r * .25f, t), 20, 0f, 0f); p.Lump("dark", at + Vector3.forward * .02f, Vector3.one * r * .5f, 0f, 0f, 10); }
            foreach (var x in new[] { -.52f, .52f }) { Cone(chest, new Vector3(x, .46f, .48f), .2f, "paper"); Cone(chest, new Vector3(x, -.46f, .48f), .2f, "paper"); } chest.Rope(new Vector3(-.6f, -.7f, .5f), new Vector3(.5f, -.72f, .5f), .22f, .022f, "dark"); yield return ("giant/chest", chest);
            var head = new Pile(); head.Tube("iron", new[] { new Vector3(0f, -.1f, 0f), new Vector3(0f, .22f, 0f) }, _ => .06f, 8, 0f, 0f); head.Tube("brass", new[] { new Vector3(0f, .3f, -.3f), new Vector3(0f, .3f, -.1f), new Vector3(0f, .3f, .15f), new Vector3(0f, .3f, .42f), new Vector3(0f, .3f, .5f) }, t => .07f + .3f * t * t, 16, 0f, .05f); head.Lump("bulb", new Vector3(0f, .3f, .3f), Vector3.one * .16f, 0f, 0f, 8); yield return ("giant/head", head);
            var hips = new Pile(); hips.Box("wood#dark", Vector3.zero, no, new Vector3(1.05f, .36f, .6f), .1f, .03f); foreach (var x in new[] { -.45f, .45f }) hips.Tube("iron", new[] { new Vector3(x, -.05f, -.36f), new Vector3(x, -.05f, .36f) }, _ => .12f, 10, 0f, 0f); yield return ("giant/hips", hips);
            var foot = new Pile(); foot.Box("iron", new Vector3(0f, .07f, .12f), no, new Vector3(.4f, .14f, .74f), .05f, .02f); yield return ("giant/foot", foot);
            // the three screws: turned with a crank, pushed with a lever, pulled out by the cone
            var elbow = new Pile(); elbow.Tube("brass", new[] { new Vector3(0f, 0f, -.1f), new Vector3(0f, 0f, .16f) }, _ => .1f, 6, 0f, 0f); elbow.Beam("iron", new Vector3(0f, 0f, .17f), new Vector3(0f, .3f, .17f), .05f, .04f, 0f); elbow.Beam("wood#trim", new Vector3(0f, .29f, .16f), new Vector3(0f, .29f, .34f), .05f, .05f, 0f); yield return ("giant/elbow", elbow);
            var lever = new Pile(); lever.Tube("brass", new[] { new Vector3(-.12f, 0f, 0f), new Vector3(.12f, 0f, 0f) }, _ => .11f, 6, 0f, 0f); lever.Beam("iron", Vector3.zero, new Vector3(0f, .62f, .1f), .06f, .05f, 0f); lever.Beam("wood#trim", new Vector3(-.14f, .62f, .1f), new Vector3(.14f, .62f, .1f), .05f, .05f, 0f); yield return ("giant/lever", lever);
            var cone = new Pile(); Cone(cone, Vector3.zero, .42f, "red"); foreach (var x in new[] { -.24f, .24f }) cone.Tube("brass", new[] { new Vector3(x, -.1f, .08f), new Vector3(x, -.06f, .17f), new Vector3(x, .06f, .17f), new Vector3(x, .1f, .08f) }, _ => .022f, 6, 0f, 0f); yield return ("giant/cone", cone);
        }
    }
}
