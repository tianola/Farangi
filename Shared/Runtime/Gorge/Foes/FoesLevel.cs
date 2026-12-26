using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>The fights belong to no place, but they need what a level has: words, ears and verbs. It has no ground, so nobody is ever in it.</summary>
    public sealed class FoesLevel : GorgeLevel
    {
        public override string Id => "foes";
        public override int Layer => 0;
        public override bool Apart => true;
        public override void Noise(GorgeGame g, P3 at, float loud, PlayerState who) => g.Hear(at, loud, who);
        public override void Words(IDictionary<string, string> text) { }
    }
}
