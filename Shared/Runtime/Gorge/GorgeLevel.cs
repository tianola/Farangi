using System.Collections.Generic;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// One place of the gorge with everything that belongs to it alone: its map, words, things, story, trials and rules.
    /// There is one object for each level and any number of games on a host, so a level keeps nothing in fields.
    /// What it must remember lies in the game: marks (saved), movers (seen by everybody in every tick), grips and flags.
    /// </summary>
    public abstract class GorgeLevel
    {
        public abstract string Id { get; }
        /// <summary>How deep the farm counts it, 0 to 6: what the way up takes there, what lies there, which notes come after it.</summary>
        public abstract int Layer { get; }
        /// <summary>Beside the way down, like the festival: it is only where its Realms are.</summary>
        public virtual bool Apart => false;
        public virtual IEnumerable<Realm> Realms { get { yield break; } }
        public virtual void Map(GorgePlace p) { }
        /// <summary>Sentences by key. A level may say a line of GorgeText in its own way.</summary>
        public virtual void Words(IDictionary<string, string> text) { }
        public virtual IEnumerable<ItemDef> Items { get { yield break; } }
        public virtual IEnumerable<StoryBeat> Beats { get { yield break; } }
        public virtual IEnumerable<Trial> Trials { get { yield break; } }

        /// <summary>When a farm is loaded or made: add what an older save does not know.</summary>
        public virtual void Mend(GorgeGame g) { }
        /// <summary>Thirty times a second, on the host only. Ask first whether anybody is near.</summary>
        public virtual void Step(GorgeGame g) { }
        /// <summary>After the last hour of a day, while it is still that day, and after the first light of the next.</summary>
        public virtual void Dusk(GorgeGame g) { }
        public virtual void Dawn(GorgeGame g) { }

        /// <summary>What this level tells, for the journal. Only data; the rules call Learn when somebody finds a clue.</summary>
        public virtual LevelStory Story => null;
        /// <summary>How fast feet go here: 1 as always, less in water or in a crowd. Asked on the host and by every guest, so it follows only from what both know.</summary>
        public virtual float Pace(GorgeGame g, PlayerState p) => 1f;
        /// <summary>
        /// Moves a body that the level has taken over with Led: along a beam, on a swinging hook. False gives it back to its own feet.
        /// It runs on the host and as a guess at every guest, so it changes the body and nothing else.
        /// </summary>
        public virtual bool Lead(GorgeGame g, Body b, GorgeInput input, float seconds) => false;

        /// <summary>What can be done at a spot of an own kind, or null.</summary>
        public virtual GorgeOffer Offer(GorgeGame g, PlayerState p, Spot s) => null;
        /// <summary>Does an own verb, or returns null when it belongs to somebody else.</summary>
        public virtual GorgeReply? Act(GorgeGame g, PlayerState p, GorgeAct a) => null;
        /// <summary>What pushes an own mechanism besides hands and its own weight, in hands.</summary>
        public virtual float Push(GorgeGame g, Grip grip, GripState now) => 0f;
        /// <summary>Somebody or something was loud. One is a shout, a careful step is nothing.</summary>
        public virtual void Noise(GorgeGame g, P3 at, float loud, PlayerState who) { }
        /// <summary>How an automatic player opens the gate of a trial, with the same hands as a person.</summary>
        public virtual IEnumerable<GorgeInput> Solve(GorgeBot bot, Trial trial) { yield break; }
    }

    public static class GorgeLevels
    {
        /// <summary>From the top to the bottom. The hall of the music lies beside the fronts and comes last, because its rock is cut out of theirs.</summary>
        public static readonly GorgeLevel[] All = { new FarmLevel(), new TownLevel(), new FrontsLevel(), new ForestLevel(), new StageLevel(), new SeaLevel(), new BottomLevel(), new RaveLevel(), new FoesLevel() };
    }
}
