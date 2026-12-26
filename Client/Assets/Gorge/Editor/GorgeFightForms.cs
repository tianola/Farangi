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
        }
    }
}
