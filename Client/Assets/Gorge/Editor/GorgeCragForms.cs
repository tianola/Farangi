using System.Collections.Generic;
using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>What a rock is climbed by, copied while playing: every kind of hold looks like what it does. The rock lies at zero and z points out of it.</summary>
    internal static class GorgeCragForms
    {
        public static IEnumerable<(string id, Pile pile)> All()
        {
            var face = new Pile(); face.Lump("wall", Vector3.zero, Vector3.one * .2f); yield return ("crag/face", face);
            var firm = new Pile(); firm.Lump("wall", new Vector3(0f, -.03f, .02f), new Vector3(.24f, .13f, .2f), .3f, .1f, 12, 0, .21f); firm.Lump("wall", new Vector3(.05f, -.1f, 0f), new Vector3(.16f, .12f, .14f), .3f, 0f, 10, 0, .63f); yield return ("crag/firm", firm);
            var edge = new Pile(); edge.Box("wall", new Vector3(0f, -.045f, .03f), Quaternion.Euler(4f, 0f, 0f), new Vector3(.66f, .09f, .27f), .55f, .03f); edge.Lump("wall", new Vector3(-.12f, -.13f, 0f), new Vector3(.4f, .16f, .18f), .25f, 0f, 12, 0, .37f); yield return ("crag/edge", edge);
            var crack = new Pile(); crack.Box("front#dark", new Vector3(0f, 0f, .005f), Quaternion.Euler(0f, 0f, 7f), new Vector3(.055f, .44f, .05f), 0f, .004f, .3f); foreach (var s in new[] { -1f, 1f }) crack.Lump("wall", new Vector3(s * .085f, .015f * s, 0f), new Vector3(.12f, .5f, .13f), .22f, .05f, 10, 0, .5f + s * .3f); yield return ("crag/crack", crack);
            var loose = new Pile(); loose.Lump("earth", new Vector3(0f, -.03f, .04f), new Vector3(.22f, .16f, .19f), .45f, 0f, 9, 0, .81f); foreach (var (x, y) in new[] { (-.13f, -.1f), (.12f, -.12f), (.02f, -.15f) }) loose.Lump("earth", new Vector3(x, y, .02f), Vector3.one * .06f, .4f, 0f, 7); yield return ("crag/loose", loose);
            var wet = new Pile(); wet.Lump("earth#wet", new Vector3(0f, -.03f, .02f), new Vector3(.24f, .14f, .2f), .2f, 0f, 14, 0, .44f); wet.Tube("earth#wet", new[] { new Vector3(0f, -.08f, .05f), new Vector3(.02f, -.3f, .02f), new Vector3(.01f, -.62f, 0f) }, t => .05f * (1f - .8f * t), 7, 0f, 0f); yield return ("crag/wet", wet);
            var crumb = new Pile(); crumb.Lump("earth", Vector3.zero, Vector3.one * .045f, .4f, 0f, 6); yield return ("crag/crumb", crumb);
        }
    }
}
