using System;

namespace StorybookFarm.Gorge
{
    /// <summary>
    /// One kind of foe. A level writes its own on top of this and hands it over in GorgeArena.Foes. One object serves every foe of its kind in every game,
    /// so whatever a single foe remembers lies in its FoeState.
    /// </summary>
    public abstract class GorgeFoe
    {
        public abstract string Kind { get; }
        public virtual int Life => 4;
        /// <summary>How loud a good blow on it is. One is a shout: cloth .3, wood .5, scrap 1.</summary>
        public virtual float Loud => .5f;
        /// <summary>Thirty times a second, on the host only.</summary>
        public abstract void Step(GorgeGame g, FoeState f);
        /// <summary>A blow landed. True when the kind has dealt with it, false for the usual: it loses life, steps back and falls at zero.</summary>
        public virtual bool Struck(GorgeGame g, FoeState f, PlayerState by, int much, bool strong) => false;

        /// <summary>Whether hands can pull something out of it when it is off its balance, and how hard it pulls back; one good arm has 1.35. Do(g, f, "open") puts it off its balance for two beats.</summary>
        public virtual bool Pulls => true;
        public virtual float Strength => .35f;
        /// <summary>Whether hands can get hold of it right now. As a rule it has to be off its balance.</summary>
        public virtual bool Yields(GorgeGame g, FoeState f) => f.act == "open" || f.act == "miss" || f.act == "hurt" || f.act == "tug";
        /// <summary>Metres a second up to which it lets itself be drawn. Whoever is quicker startles it; whoever is not calms it, and it goes. 0 for the usual tug of war.</summary>
        public virtual float Gentle => 0f;
        /// <summary>How hard it is to throw off its balance. A Gatherer is 1.</summary>
        public virtual float Mass => 1f;
        /// <summary>Whether it goes on in the level below when it falls over an edge. A kind that only lives by the things of its own level does not.</summary>
        public virtual bool Wanders => true;
        /// <summary>It wants nothing bad from anybody, so it is no danger and no fight.</summary>
        public virtual bool Harmless => false;
        /// <summary>The level it belongs to, for a kind that no level brings along itself.</summary>
        public virtual string Home => null;
        /// <summary>Somebody has slowly drawn out all there was. True when the kind has dealt with it, false when it calms down and leaves.</summary>
        public virtual bool Drawn(GorgeGame g, FoeState f, PlayerState by) => false;
        /// <summary>Something was loud near it. It already knows where and who.</summary>
        public virtual void Heard(GorgeGame g, FoeState f, P3 at, float loud, PlayerState who) { }

        protected static void Do(GorgeGame g, FoeState f, string act) => g.Do_(f, act);
        /// <summary>The closest one it may attack, in its own level.</summary>
        protected static PlayerState Prey(GorgeGame g, FoeState f, float far) => g.Prey(f, far);
        /// <summary>Whom it has made out by itself, for a foe that is busy with its own work.</summary>
        protected static PlayerState Notice(GorgeGame g, FoeState f) => g.Notice(f);
        protected static bool Uneasy(GorgeGame g, FoeState f, out P3 at) => g.Uneasy(f, out at);
        /// <summary>Ask in every tick while it stands close enough. Until it is its turn, let it Circle.</summary>
        protected static bool MayAttack(GorgeGame g, FoeState f, PlayerState p) => g.MayAttack(f, p);
        protected static void Circle(GorgeGame g, FoeState f, PlayerState p) => g.Circle(f, p);
        /// <summary>Walks for one tick, around whatever stands between.</summary>
        protected static void Toward(GorgeGame g, FoeState f, P3 to, float pace) => g.Toward(f, to, pace);
        /// <summary>Whether the place beat just now, so that a foe only acts when it can be foreseen.</summary>
        protected static bool Beats(GorgeGame g, FoeState f, int many = 1) => g.Beats(f, many);
        /// <summary>Reaches out. True when it touched somebody and took something.</summary>
        protected static bool Reach(GorgeGame g, FoeState f, PlayerState p) => g.Reach_(f, p, (p.body.At - f.at).Length);
        /// <summary>Hurt, stumbling or leaving: true while the usual rules move it.</summary>
        protected static bool Reels(GorgeGame g, FoeState f) => g.Reels(f);
        protected static void Tell(GorgeGame g, FoeState f, string what, PlayerState who = null) => g.Tell_(what, who, f.at, f.kind);
        protected static float Way(P3 from, P3 to) => MathF.Atan2(to.x - from.x, to.z - from.z) * 180f / MathF.PI;
    }
}
