using UnityEngine;

namespace StorybookFarm.Rim
{
    /// <summary>A person cut out of card. It never moves while you can see it.</summary>
    public sealed class RimPerson : MonoBehaviour
    {
        public Vector3[] Places = new Vector3[0]; public RimPaper Rule = new RimPaper(); public Renderer Card; public bool Turns = true; public int Moves { get; private set; }
        public bool Tick(float step, bool seen, Vector3 to)
        {
            Rule.Places = Places.Length; var next = Places.Length > 0 ? Places[Mathf.Min(Rule.Place + 1, Places.Length - 1)] : transform.position; var flat = to - next; flat.y = 0f; var moved = Rule.Tick(seen, flat.magnitude, step); if (moved) { transform.position = next; Moves++; }
            if (Turns && !seen) { var d = to - transform.position; d.y = 0f; if (d.sqrMagnitude > .04f) transform.rotation = Quaternion.LookRotation(d); } return moved;
        }
    }
}
