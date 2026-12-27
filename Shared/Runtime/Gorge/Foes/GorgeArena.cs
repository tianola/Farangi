using System;
using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>A level that has its own way of fighting says so here. Without it the numbers of GorgeArena.Usual hold.</summary>
    public interface IGorgeFights { GorgeArena Arena { get; } }

    /// <summary>What a level gives to a fight: its pulse, how crowded and how sudden it gets, what is taken there and where one wakes up. One object serves every game on a host, so it keeps nothing.</summary>
    public class GorgeArena
    {
        public GorgePulse Beat = new GorgePulse(GorgeGame.OwnBeat);
        public int Together = 1;     // how many attack one player at the same time
        public float Warn = .9f;     // the shortest warning before an arm reaches out
        public int Takes = Sense.Colour;

        /// <summary>Asked on the host and by every guest, so it follows only from what both know.</summary>
        public virtual GorgePulse Pulse(GorgeGame g, P3 at) => Beat;
        /// <summary>A corner where nobody bothers anybody.</summary>
        public virtual bool Safe(GorgeGame g, P3 at) => false;
        /// <summary>How light it is at a point, 0 to 1. Here goes what a level knows about lamps, fog and its moon.</summary>
        public virtual float Light(GorgeGame g, P3 at) => 1f;
        /// <summary>How sharp this foe is towards this player, 1 as usual. Here go charms and what somebody owns.</summary>
        public virtual float Eyes(GorgeGame g, FoeState f, PlayerState p) => 1f;
        /// <summary>How far noise carries, 1 as usual.</summary>
        public virtual float Ears(GorgeGame g, P3 at) => 1f;
        /// <summary>Where somebody wakes who lost. Null: at the last wake or telephone of the level they have passed, which never opens a way.</summary>
        public virtual P3? Wake(GorgeGame g, PlayerState p) => null;
        /// <summary>Where something lies that got away and belongs in this level. Null: where other lost things lie.</summary>
        public virtual P3? Rest(GorgeGame g, int sense) => null;
        /// <summary>The kinds this level brings along.</summary>
        public virtual IEnumerable<GorgeFoe> Foes { get { yield break; } }

        /// <summary>For levels that have not said anything yet. How many and how sudden follows section 6 of combat.md.</summary>
        public static GorgeArena Usual(string level) => level != null && Known.TryGetValue(level, out var a) ? a : Nowhere;
        private static readonly GorgeArena Nowhere = new GorgeArena();
        private static readonly Dictionary<string, GorgeArena> Known = new Dictionary<string, GorgeArena>
        {
            ["farm"] = new AtHome(),
            ["town"] = new GorgeArena { Beat = new GorgePulse(4f), Warn = .85f, Takes = Sense.Breath },
            ["fronts"] = new GorgeArena { Beat = new GorgePulse(1.5f, 0f, .3f), Together = 2, Warn = .75f, Takes = Sense.Colour },
            ["rave"] = new AtParty(),
            ["forest"] = new GorgeArena { Beat = new GorgePulse(1.2f), Together = 2, Warn = .6f, Takes = Sense.Sound },
            ["stage"] = new GorgeArena { Beat = new GorgePulse(1f), Together = 3, Warn = .55f, Takes = Sense.Names },
            ["sea"] = new GorgeArena { Beat = new GorgePulse(2.4f), Warn = .5f, Takes = Sense.Faces },
            ["bottom"] = new GorgeArena { Beat = new GorgePulse(GorgeGame.OwnBeat), Warn = .45f, Takes = Sense.Names }
        };

        private sealed class AtHome : GorgeArena { public override P3? Wake(GorgeGame g, PlayerState p) => g.Place.Spot("bed").At; }

        private sealed class AtParty : GorgeArena
        {
            public AtParty() { Beat = new GorgePulse(GorgeGame.PartyBeat); Together = 3; Warn = .5f; Takes = Sense.Sound; }
            private static readonly GorgePulse Heart = new GorgePulse(GorgeGame.PartyBeat * 2f); // what goes on under the floor when nobody plays
            public override GorgePulse Pulse(GorgeGame g, P3 at) => g.State.rave.hush > 0f ? Heart : Beat;
            public override bool Safe(GorgeGame g, P3 at) => GorgeMap.Camp(at);
            public override P3? Wake(GorgeGame g, PlayerState p) { var spots = GorgeMap.Crowd; return spots[g.State.Roll(spots.Length)]; }
        }
    }
}
