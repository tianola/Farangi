using UnityEngine;

namespace StorybookFarm.Gorge
{
    /// <summary>Hands the town what the host says has happened, the day's wind and the ground under a foot.</summary>
    public sealed class GorgeCrowdView : GorgeLevelView
    {
        public GorgeCrowd Crowd; private GorgeGround _ground;

        public override void Begin(GorgeLook look, GorgeGame game)
        {
            base.Begin(look, game); _ground = null; if (game == null) return;
            _ground = new GorgeGround(game.Place);
            Crowd.Ground = at => _ground.Under(at.x, at.y, at.z, out _)?.Look;
        }

        public override void Happened(GorgeEvent e)
        {
            if (Game != null && Crowd != null) Crowd.Heard.Hear(e, Game.State.clock);
        }

        public override void Show(Vector3 at, float step)
        {
            if (Game != null && Crowd != null) Crowd.Day = GorgeWindDay.From((uint)Game.State.day * 2654435761u, Game.State.wind);
        }
    }
}
