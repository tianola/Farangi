using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What belongs to the boats and is copied while playing: an oar, the pins it turns in, a metre of line, the post of a jetty and the fog inside.</summary>
    internal static class GorgeHullForms
    {
        public static IEnumerable<(string id, Pile pile)> All()
        {
            var no = Quaternion.identity;
            // The handle begins at zero and the blade lies along +z.
            var oar = new Pile(); oar.Beam("silver", Vector3.zero, Vector3.forward * 1.72f, .045f, .045f, 0f); oar.Beam("wood#trim", Vector3.forward * -.02f, Vector3.forward * .3f, .055f, .055f, 0f); oar.Box("iron", new Vector3(0f, 0f, .56f), no, new Vector3(.065f, .065f, .1f), 0f); oar.Box("silver", new Vector3(0f, 0f, 1.92f), no, new Vector3(.024f, .16f, .5f), .1f); yield return ("boat/oar", oar);
            var pins = new Pile(); foreach (var s in new[] { -1f, 1f }) { pins.Beam("silver", new Vector3(s * .44f, .36f, -.45f), new Vector3(s * .66f, .39f, -.45f), .07f, .05f, 0f); foreach (var z in new[] { -.51f, -.39f }) pins.Beam("iron", new Vector3(s * .62f, .38f, z), new Vector3(s * .62f, .54f, z), .02f, .02f, 0f); } yield return ("boat/pins", pins);
            var rope = new Pile(); rope.Rope(Vector3.zero, Vector3.forward, 0f, .017f, "rope", 2); yield return ("boat/rope", rope);
            var post = new Pile(); post.Beam("wood#trim", new Vector3(0f, -.2f, 0f), new Vector3(0f, .72f, 0f), .13f, .13f, .2f); post.Beam("iron", new Vector3(-.16f, .58f, 0f), new Vector3(.16f, .58f, 0f), .03f, .03f, 0f);
            for (var k = 0; k < 5; k++) post.Tube("rope", Enumerable.Range(0, 15).Select(i => new Vector3(Mathf.Cos(i * .4488f + k) * (.13f + .012f * k), .34f + k * .034f, Mathf.Sin(i * .4488f + k) * (.13f + .012f * k))).ToArray(), t => .016f, 5); yield return ("boat/post", post);
            var fog = new Pile(); fog.Disc("paper", Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), .5f); yield return ("boat/fog", fog);
        }
    }
}
