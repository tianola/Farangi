using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookFarm.Gorge
{
    // Names that hang on nails where no path goes. Whoever takes one down finds its owner in the town the next morning.
    public sealed partial class GorgeGame
    {
        public const string Tailor = "tailor", Roper = "roper", Postman = "postman", Cook_ = "cook", Singer = "singer", Lamper = "lamper", Own = "own";
        /// <summary>The six who were forgotten, from the top of the gorge to the bottom. The seventh name is the player's.</summary>
        public static readonly string[] Forgotten = { Tailor, Roper, Postman, Cook_, Singer, Lamper };
        public const int Sayings = 3; public const float WhistleFar = 34f, WhistleTall = 16f, WhistleEvery = 6f, SongFar = 9f, SongFrom = 19 * 60f, SongTo = 24 * 60f, SongGives = .012f;

        public bool Named(string who) => State.Has("name.", who);
        public bool Back(string who) => State.Has("back.", who);
        /// <summary>Somebody who is back helps from the first time they are spoken to.</summary>
        public bool Met(string who) => State.Has("met.", who);
        public int Returned => Forgotten.Count(Back);
        /// <summary>What the shop pays half as much again for today, or null.</summary>
        public string Wanted => string.IsNullOrEmpty(State.wanted) ? null : State.wanted;
        public bool Singing => Met(Singer) && State.clock >= SongFrom && State.clock <= SongTo;

        /// <summary>Whether a name is still on its nail. The player's own appears when the other six are home.</summary>
        public bool Hangs(string who) => !Named(who) && (who != Own || AllBack);
        private bool AllBack { get { foreach (var w in Forgotten) if (!Back(w)) return false; return true; } }

        private GorgeReply TakeName(PlayerState p, string target)
        {
            if (At(p, target, "name") is not { } s) return GorgeReply.No("no.far"); if (!Hangs(s.Data)) return GorgeReply.No("no.empty"); State.Flag("name." + s.Data);
            if (s.Data == Own) foreach (var o in State.players) o.body.loss[Sense.Names] = 0f; return GorgeReply.Yes("yes.name." + s.Data);
        }

        private GorgeReply Talk(PlayerState p, string target)
        {
            if (At(p, target, "neighbour") is not { } s || !Back(s.Data)) return GorgeReply.No("no.far"); if (!Met(s.Data)) { State.Flag("met." + s.Data); Wear(); return GorgeReply.Yes("say." + s.Data + ".0"); } if (s.Data == Roper && HasHerRope && !State.Has("tied.told")) { var asked = State.Has("tied.shown"); State.Flag(asked ? "tied.told" : "tied.shown"); return GorgeReply.Yes(asked ? "say.roper.still" : "say.roper.rope"); } return GorgeReply.Yes("say." + s.Data + "." + (1 + State.day % (Sayings - 1)));
        }

        private void NamesOvernight() { foreach (var who in Forgotten) if (Named(who) && !Back(who)) { State.Flag("back." + who); Tell("back", null, Place.Spot("n." + who).At, who); } }

        // Neither may use the dice: an older save has to go on exactly as it would have.
        private void NamesDawn()
        {
            var s = State; var mix = (uint)s.day * 2654435761u; mix ^= mix >> 15; s.wind = s.day > 1 && !s.rain && mix % 4 == 0; var deep = s.players.Count == 0 ? 1 : Math.Max(1, s.players.Max(p => p.far));
            var kinds = GorgeItems.All.Where(i => i.Kind == "find" && i.Price > 0 && i.Layer <= deep).ToArray(); s.wanted = s.day < 2 ? null : kinds[(int)(mix / 4 % (uint)kinds.Length)].Id;
        }

        // ---- the whistle ----

        // The nearest thing worth finding answers. Below the town another voice sometimes answers first.
        private GorgeReply Whistle(PlayerState p)
        {
            if (Masked(p)) return GorgeReply.No("no.mask"); if (p.hush > 0f) return GorgeReply.No("no.whistle"); p.hush = WhistleEvery; var from = p.body.At; Tell("whistle", p, from); var best = default(P3); var kind = (string)null; var near = WhistleFar;
            void Try(P3 at, string what) { var far = (at - from).Length; if (far >= near || MathF.Abs(at.y - from.y) > WhistleTall) return; near = far; best = at; kind = what; }
            foreach (var f in State.finds) Try(Place.Spot(f.spot).At, "find"); foreach (var l in Place.Levels) if (l.Story is { } tale) foreach (var h in tale.Hides) if (!State.Has("found.", h.Id) && Place.Spot(h.Spot) is { } behind) Try(behind.At, "hide"); foreach (var s in Place.Spots) if (s.Kind == "name" && Hangs(s.Data)) Try(s.At, "name");
            var liar = State.voices.Where(v => !v.quiet).Select(v => Place.Spot(v.id).At).Where(at => (at - from).Length < WhistleFar).ToArray(); if (liar.Length > 0 && State.Roll(3) == 0) { best = liar[0]; kind = "voice"; } if (kind == null) return GorgeReply.Yes("yes.whistle.none"); Tell("echo", p, best, kind); return GorgeReply.Yes();
        }

        // Whoever stands and listens to the song gets back a little of what the climb took.
        private void Song(PlayerState p, bool still)
        {
            if (!still || !Singing || !Near(p, Place.Spot("n." + Singer).At, SongFar)) return; var l = p.body.loss; l[Sense.Sound] = MathF.Max(0f, l[Sense.Sound] - SongGives * Tick); l[Sense.Colour] = MathF.Max(0f, l[Sense.Colour] - SongGives * Tick);
        }
    }
}
