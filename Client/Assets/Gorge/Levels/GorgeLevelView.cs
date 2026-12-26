using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// The top of a level's own scene. It brings parts, shapes and lamps by name, exactly like the scene of the whole gorge, and may do more:
    /// a level that needs its own movement derives from this in Levels/Its name/. It is there only while somebody is near, so it keeps nothing the rules need.
    /// </summary>
    public class GorgeLevelView : MonoBehaviour
    {
        public string Level; public NamedPart[] Parts = new NamedPart[0], Templates = new NamedPart[0]; public Light[] Lamps = new Light[0];
        /// <summary>With an own light the air changes over the soft border of its Realm. Without one it has the light of its height.</summary>
        public bool Lit; public GorgeMood Mood;
        protected GorgeLook Look { get; private set; } protected GorgeGame Game { get; private set; }

        /// <summary>When its scene has loaded, and again when the screen shows another farm.</summary>
        public virtual void Begin(GorgeLook look, GorgeGame game) { Look = look; Game = game; }
        /// <summary>Every frame. At is the own player.</summary>
        public virtual void Show(Vector3 at, float step) { }
        public virtual void Happened(GorgeEvent e) { }
        /// <summary>Before its scene goes away.</summary>
        public virtual void End() { }
    }
}
